import { readFileSync, readdirSync } from 'node:fs';
import { join, relative } from 'node:path';

const verbs = new Set(['get', 'post', 'put', 'patch', 'delete', 'head', 'options']);
const services = { authApi: 'auth', clientesApi: 'clientes', cobrosApi: 'cobros' };
const placeholder = '{param}';
const unique = (items) => [...new Set(items)];
const combine = (left, right) => left.flatMap((a) => right.map((b) => a + b));
const canonical = (path) => path.replace(/\{[^/{}]+\}/g, placeholder).replace(/\/$/, '');

function* files(directory) {
  for (const item of readdirSync(directory, { withFileTypes: true })) {
    const path = join(directory, item.name);
    if (item.isDirectory()) yield* files(path);
    else if (item.isFile() && item.name.endsWith('.ts') && !item.name.endsWith('.spec.ts')) yield path;
  }
}

// Inspect actual HttpClient call sites, not a separately maintained list of routes.
// Unknown expressions fail closed; a new construction must be reviewed explicitly.
export function scanFrontend(ts, sourceRoot) {
  const routes = [];
  for (const path of files(sourceRoot)) {
    const source = ts.createSourceFile(path, readFileSync(path, 'utf8'), ts.ScriptTarget.Latest, true);
    const walk = (node, visit) => { visit(node); ts.forEachChild(node, (child) => walk(child, visit)); };
    const sourceName = relative(sourceRoot, path).replaceAll('\\', '/');
    walk(source, (classNode) => {
      if (!ts.isClassDeclaration(classNode)) return;
      const members = new Map(classNode.members.filter((m) => m.name && ts.isIdentifier(m.name)).map((m) => [m.name.text, m]));
      const calls = [];
      walk(classNode, (node) => { if (ts.isCallExpression(node)) calls.push(node); });
      const thisMember = (node) => ts.isPropertyAccessExpression(node) && node.expression.kind === ts.SyntaxKind.ThisKeyword;
      const evaluate = (node, owner, bindings = new Map(), depth = 0) => {
        if (!node || depth > 20) throw new Error(`Unresolved route in ${sourceName}`);
        const ev = (n, o = owner, b = bindings) => evaluate(n, o, b, depth + 1);
        if (ts.isStringLiteral(node) || ts.isNoSubstitutionTemplateLiteral(node)) return [node.text];
        if (ts.isParenthesizedExpression(node)) return ev(node.expression);
        if (ts.isConditionalExpression(node)) return unique([...ev(node.whenTrue), ...ev(node.whenFalse)]);
        if (ts.isTemplateExpression(node)) {
          let values = [node.head.text];
          for (const span of node.templateSpans) values = combine(combine(values, ev(span.expression)), [span.literal.text]);
          return values;
        }
        if (ts.isPropertyAccessExpression(node)) {
          if (node.expression.getText(source) === 'environment' && Object.hasOwn(services, node.name.text)) return [`/${services[node.name.text]}-api`];
          if (thisMember(node)) {
            const member = members.get(node.name.text);
            if (member && ts.isPropertyDeclaration(member) && member.initializer) return ev(member.initializer, member, new Map());
          }
        }
        if (ts.isCallExpression(node)) {
          if (ts.isIdentifier(node.expression) && node.expression.text === 'encodeURIComponent' && node.arguments.length === 1) return [placeholder];
          if (thisMember(node.expression)) {
            const method = members.get(node.expression.name.text);
            if (method && ts.isMethodDeclaration(method) && method.body) {
              const local = new Map();
              method.parameters.forEach((p, index) => { if (ts.isIdentifier(p.name)) local.set(p.name.text, node.arguments[index] ? () => ev(node.arguments[index]) : () => ev(p.initializer)); });
              const returns = method.body.statements.filter(ts.isReturnStatement);
              if (returns.length === 1) return ev(returns[0].expression, method, local);
            }
          }
        }
        if (ts.isIdentifier(node)) {
          if (bindings.has(node.text)) return bindings.get(node.text)();
          if (owner && ts.isMethodDeclaration(owner) && owner.name && ts.isIdentifier(owner.name)) {
            const index = owner.parameters.findIndex((p) => ts.isIdentifier(p.name) && p.name.text === node.text);
            if (index >= 0) {
              const matching = calls.filter((c) => thisMember(c.expression) && c.expression.name.text === owner.name.text);
              if (matching.length && matching.every((c) => c.arguments[index])) return unique(matching.flatMap((c) => ev(c.arguments[index], undefined, new Map())));
            }
          }
        }
        throw new Error(`Unsupported route expression in ${sourceName}: ${node.getText(source)}`);
      };
      for (const call of calls) {
        const expr = call.expression;
        if (!ts.isPropertyAccessExpression(expr) || !thisMember(expr.expression) || expr.expression.name.text !== 'http') continue;
        const verb = expr.name.text;
        if (!verbs.has(verb)) throw new Error(`Unsupported HttpClient method ${verb} in ${sourceName}`);
        let owner = call.parent;
        while (owner && !ts.isMethodDeclaration(owner)) owner = owner.parent;
        const line = source.getLineAndCharacterOfPosition(call.getStart(source)).line + 1;
        for (const value of unique(evaluate(call.arguments[0], owner))) {
          const match = /^\/(auth|clientes|cobros)-api(\/api\/[^?#]+)$/.exec(value);
          if (!match) throw new Error(`Unsupported API URL in ${sourceName}:${line}: ${value}`);
          routes.push({ service: match[1], method: verb.toUpperCase(), path: canonical(match[2]), source: `${sourceName}:${line}` });
        }
      }
    });
  }
  if (!routes.length) throw new Error('No frontend API calls found');
  return routes.sort((a, b) => `${a.service} ${a.method} ${a.path} ${a.source}`.localeCompare(`${b.service} ${b.method} ${b.path} ${b.source}`));
}

export function compareFrontend(routes, documents) {
  const available = new Set();
  for (const { name, document } of documents) {
    for (const [path, operations] of Object.entries(document.paths)) {
      for (const verb of verbs) if (operations[verb]) available.add(`${name} ${verb.toUpperCase()} ${canonical(path)}`);
    }
  }
  return routes.filter((route) => !available.has(`${route.service} ${route.method} ${route.path}`));
}

// Compare complete endpoint and component definitions, independent of JSON member order.
export function contractChanges(previous, current) {
  const canonicalJson = (value) => {
    if (Array.isArray(value)) return value.map(canonicalJson);
    if (value !== null && typeof value === 'object') return Object.fromEntries(Object.keys(value).sort().map(key => [key, canonicalJson(value[key])]));
    return value;
  };
  const changes = [];
  for (const area of ['paths', 'components', 'security', 'webhooks']) {
    if (JSON.stringify(canonicalJson(previous[area])) !== JSON.stringify(canonicalJson(current[area]))) changes.push(area);
  }
  return changes;
}

// Inspect the importable collections, including nested folders. Health routes are
// separately checked by real readiness tests; Swagger need not expose them.
export function scanPostman(collection) {
  const result = [];
  function visit(items) {
    if (!Array.isArray(items)) throw new Error('Invalid Postman item list');
    for (const item of items) {
      if (item.item) { visit(item.item); continue; }
      const request = item.request;
      const raw = typeof request?.url === 'string' ? request.url : request?.url?.raw;
      const method = request?.method?.toUpperCase();
      const match = typeof raw === 'string' && /^\{\{(auth|clientes|cobros)Url\}\}(\/[^?#]+)(?:\?[^#]*)?$/.exec(raw);
      if (!match || !verbs.has(method?.toLowerCase())) throw new Error(`Unsupported Postman request: ${item.name}`);
      const [, service, path] = match;
      if (method === 'GET' && ['/health', '/health/ready'].includes(path)) continue;
      if (!path.startsWith('/api/')) throw new Error(`Unsupported Postman path: ${item.name}`);
      const parts = path.split('/').map(segment => {
        if (/^\{\{[A-Za-z0-9_]+\}\}$/.test(segment)) return placeholder;
        if (/[{}]/.test(segment)) throw new Error(`Unsupported Postman parameter: ${item.name}`);
        return segment;
      });
      result.push({service, method, path: parts.join('/'), source: item.name});
    }
  }
  visit(collection.item);
  if (!result.length) throw new Error('No Postman API requests found');
  return result;
}

export function comparePostman(routes, documents) {
  return routes.filter(route => !documents.some(({name, document}) => name === route.service &&
    Object.entries(document.paths).some(([path, operations]) => {
      if (!operations[route.method.toLowerCase()]) return false;
      const expected = canonical(path).split('/');
      const actual = canonical(route.path).split('/');
      return expected.length === actual.length && expected.every((segment, index) =>
        segment === actual[index] || segment === placeholder);
    })));
}
