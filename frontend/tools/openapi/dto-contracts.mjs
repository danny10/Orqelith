import { join, resolve } from 'node:path';

// Structural contract review, not business validation. Only in-document refs are resolved.
export function compareDto(ts, checker, type, schema, document, direction, location, path = '$', seen = new Map()) {
  const issues = [];
  const add = (message) => issues.push(`${path}: ${message}`);
  if (!schema || typeof schema !== 'object') return [`${path}: missing schema`];
  if (schema.$ref) {
    if (!schema.$ref.startsWith('#/')) return [`${path}: unsupported external reference`];
    const target = schema.$ref.slice(2).split('/').reduce((v,k)=>v?.[k.replaceAll('~1','/').replaceAll('~0','~')], document);
    return compareDto(ts, checker, type, target, document, direction, location, path, seen);
  }
  const alternatives = schema.oneOf ?? schema.anyOf;
  if (alternatives?.length) {
    const results = alternatives.map(s => compareDto(ts, checker, type, s, document, direction, location, path, new Map(seen)));
    return results.some(x=>x.length===0) ? [] : results.sort((a,b)=>a.length-b.length)[0];
  }
  if (schema.allOf?.length) {
    const merge = s => s.$ref ? s.$ref.slice(2).split('/').reduce((v,k)=>v?.[k.replaceAll('~1','/').replaceAll('~0','~')],document) : s;
    const parts = schema.allOf.map(merge);
    schema = {...schema, type:'object', properties:Object.assign({}, ...parts.map(p=>p?.properties), schema.properties), required:[...new Set([...parts.flatMap(p=>p?.required??[]), ...(schema.required??[])])]};
  }
  if (type.isUnion()) {
    const branches = type.types.filter(t=>!(t.flags & (ts.TypeFlags.Null | ts.TypeFlags.Undefined)));
    if (!branches.length) return []; // nullability and conditional business requirements reviewed separately.
    const results = branches.map(t=>compareDto(ts, checker, t, schema, document, direction, location, path, new Map(seen)));
    // String/array compatibility can be intentionally widened by a consumer; an actual request branch must match.
    return results.some(x=>x.length===0) ? [] : results.sort((a,b)=>a.length-b.length)[0];
  }
  if (type.flags & (ts.TypeFlags.Any | ts.TypeFlags.Unknown)) return [`${path}: untyped contract`];
  if (type.flags & (ts.TypeFlags.Null | ts.TypeFlags.Undefined | ts.TypeFlags.Never)) return [];
  const kind = Array.isArray(schema.type) ? schema.type.find(x=>x!=='null') : schema.type ?? (schema.properties || schema.additionalProperties ? 'object' : schema.items ? 'array' : undefined);
  if (type.flags & ts.TypeFlags.StringLike) return kind==='string'?[]:[`${path}: string vs ${kind ?? 'unspecified'}`];
  if (type.flags & ts.TypeFlags.NumberLike) return ['integer','number'].includes(kind)?[]:[`${path}: number vs ${kind ?? 'unspecified'}`];
  if (type.flags & ts.TypeFlags.BooleanLike) return kind==='boolean'?[]:[`${path}: boolean vs ${kind ?? 'unspecified'}`];
  const prev = seen.get(type);
  if (prev?.has(schema)) return [];
  seen = new Map(seen); seen.set(type, new Set([...(prev??[]),schema]));
  const descend=(t,s,p)=>compareDto(ts,checker,t,s,document,direction,location,p,seen);
  if (checker.isArrayType(type) || checker.isTupleType(type)) {
    if (kind!=='array') return [`${path}: array vs ${kind ?? 'unspecified'}`];
    const item=checker.getIndexTypeOfType(type,ts.IndexKind.Number);
    return item ? descend(item,schema.items,`${path}[]`) : [`${path}: missing array element type`];
  }
  if (kind!=='object') return [`${path}: object vs ${kind ?? 'unspecified'}`];
  const props=checker.getPropertiesOfType(type);
  const dictionary=checker.getIndexTypeOfType(type,ts.IndexKind.String);
  if (dictionary && schema.additionalProperties && typeof schema.additionalProperties==='object') issues.push(...descend(dictionary,schema.additionalProperties,`${path}.*`));
  for (const prop of props) {
    const key=prop.getName();
    const target=schema.properties?.[key];
    if (!target) {
      // A response consumer can expose optional projection fields absent from one of several endpoints.
      if (!(prop.flags & ts.SymbolFlags.Optional)) add(`property ${key} absent from ${direction} schema`);
      continue;
    }
    const child=checker.getTypeOfSymbolAtLocation(prop,location);
    issues.push(...descend(child,target,`${path}.${key}`));
  }
  if (direction==='request') for (const key of schema.required??[]) if (!props.some(p=>p.getName()===key)) add(`required request property ${key} missing`);
  return issues;
}
const contentSchema = content => content?.['application/json']?.schema ?? content?.['text/json']?.schema ?? Object.entries(content??{}).find(([key])=>key.includes('json'))?.[1]?.schema;
export function checkDtoContracts(ts, frontend, routes, documents) {
  const config=ts.readConfigFile(join(frontend,'tsconfig.app.json'),ts.sys.readFile);
  if (config.error) throw new Error('Cannot read tsconfig.app.json');
  const parsed=ts.parseJsonConfigFileContent(config.config,ts.sys,frontend);
  const files=routes.map(r=>resolve(frontend,'src/app',r.source.replace(/:\d+$/,'')));
  const program=ts.createProgram([...new Set([...parsed.fileNames,...files])],{...parsed.options,noEmit:true});
  const checker=program.getTypeChecker();
  const calls=new Map();
  for (const file of new Set(files)) {
    const source=program.getSourceFile(file); if(!source) throw new Error(`Missing TypeScript source: ${file}`);
    const walk=n=>{if(ts.isCallExpression(n)&&ts.isPropertyAccessExpression(n.expression)&&n.expression.expression.getText(source)==='this.http'){
      const line=source.getLineAndCharacterOfPosition(n.getStart(source)).line+1;calls.set(`${file}:${line}:${n.expression.name.text}`,n);
    }ts.forEachChild(n,walk);};walk(source);
  }
  const results=[];
  for(const route of routes){
    const doc=documents.find(d=>d.name===route.service)?.document;
    const path=Object.keys(doc?.paths??{}).find(p=>p.replace(/\{[^/{}]+\}/g,'{param}').replace(/\/$/,'')===route.path);
    const op=doc?.paths[path]?.[route.method.toLowerCase()];
    const [,,line]=/^(.*):(\d+)$/.exec(route.source)??[];
    const call=calls.get(`${resolve(frontend,'src/app',route.source.replace(/:\d+$/,''))}:${line}:${route.method.toLowerCase()}`);
    const issues=[], notes=[];
    if(!op||!call){issues.push('Operation or call not resolved');results.push({...route,issues,notes});continue;}
    // Registration remains forbidden by explicit application policy, so there is no successful DTO to compare.
    if(route.path==='/api/auth/register'){notes.push('Registration disabled: no successful response contract.');results.push({...route,issues,notes});continue;}
    const arg=call.typeArguments?.[0];
    if(arg){
      const type=checker.getTypeFromTypeNode(arg);
      if(!(type.flags & ts.TypeFlags.Void)){
        const schemas=Object.entries(op.responses??{}).filter(([k])=>/^2\d\d$/.test(k)).map(([,v])=>contentSchema(v.content)).filter(Boolean);
        if(!schemas.length) issues.push('Successful response schema missing');
        else {const checks=schemas.map(s=>compareDto(ts,checker,type,s,doc,'response',call));if(!checks.some(x=>x.length===0))issues.push(...checks.sort((a,b)=>a.length-b.length)[0].map(x=>`response ${x}`));}
      }
    }else issues.push('Missing response type argument');
    const body=contentSchema(op.requestBody?.content);
    if(['POST','PUT','PATCH'].includes(route.method) && body && call.arguments[1]){
      const type=checker.getTypeAtLocation(call.arguments[1]);
      issues.push(...compareDto(ts,checker,type,body,doc,'request',call).map(x=>`request ${x}`));
    }else if(body && ['POST','PUT','PATCH'].includes(route.method)) issues.push('Request body missing');
    results.push({...route,issues,notes});
  }
  return {checked:results.length,issues:results.flatMap(r=>r.issues.map(message=>({source:r.source,method:r.method,path:r.path,message}))),results,limits:'Structural types and required request properties; not enum-domain, nullability, conditional branch, serialization or business-rule equivalence.'};
}
