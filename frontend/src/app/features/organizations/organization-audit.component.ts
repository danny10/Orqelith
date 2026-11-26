import { BirthDateComponent } from '../../shared/ui/birth-date.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, writePageSize, validPageSize } from '../../shared/ui/page-preferences';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { Subject, switchMap, catchError, EMPTY, finalize, timer } from 'rxjs';
import { Paged } from '../../core/api/contracts';
import { AuditEntry, AuditFilter } from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { problemMessage } from '../../core/api/problem-message';
export function auditDate(date:string,time:string,end:boolean):string|undefined{
 if(!/^\d{4}-\d{2}-\d{2}$/.test(date)|| (time&&!/^([01]\d|2[0-3]):[0-5]\d$/.test(time)))return undefined;
 const t=time|| (end?'23:59':'00:00');const d=new Date(`${date}T${t}:${end?'59.999':'00.000'}`);
 if(!Number.isFinite(d.getTime())||`${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`!==date)return undefined;return d.toISOString();
}
const labels:Record<string,string>={USUARIO_CREADO:'Usuario creado',USUARIO_ACTUALIZADO:'Usuario actualizado',USUARIO_VINCULADO:'Usuario vinculado',USUARIO_DESACTIVADO:'Cuenta desactivada',USUARIO_REACTIVADO:'Cuenta reactivada',USUARIO_HABILITADO_PENDIENTE_ORGANIZACION:'Cuenta habilitada pendiente de organización',USUARIO_SUSPENDIDO_POR_ORGANIZACION:'Cuenta suspendida por organización',USUARIO_REACTIVADO_POR_ORGANIZACION:'Cuenta reactivada por organización',USUARIO_SUSPENDIDO_POR_MEMBRESIA:'Cuenta suspendida por membresía',USUARIO_REACTIVADO_POR_MEMBRESIA:'Cuenta reactivada por membresía',INVITACION_REENVIADA:'Invitación reenviada',CONTRASENA_CAMBIADA:'Contraseña cambiada',ORGANIZACION_DESACTIVADA:'Organización desactivada',ORGANIZACION_REACTIVADA:'Organización reactivada',ORGANIZACION_CREADA:'Organización creada',ORGANIZACION_ACTUALIZADA:'Organización actualizada',MEMBRESIA_ACTUALIZADA:'Membresía actualizada',MEMBRESIA_ASIGNADA:'Organización asignada al usuario',MEMBRESIA_CREADA:'Membresía creada',CONTRASENA_INICIAL_CAMBIADA:'Contraseña inicial cambiada',ACTIVACION_ADMINISTRATIVA:'Activación administrativa',Usuario:'Usuario',Organizacion:'Organización',Membresia:'Membresía',ActualizadaUtc:'Fecha de actualización',DesactivadaUtc:'Fecha de desactivación',DesactivadaPor:'Responsable de desactivación',MotivoDesactivacion:'Motivo de desactivación',Activa:'Estado de membresía u organización',Activo:'Estado de cuenta',SuspendidoPorOrganizacion:'Suspendido por organización',Rol:'Rol',Permisos:'Permisos'};
export function auditLabel(value:string):string{return labels[value]??value;}
export function auditValue(key:string,value:string):string{if(['Activa','Activo'].includes(key))return value==='true'?'Activo/a':value==='false'?'Inactivo/a':value;if(key==='SuspendidoPorOrganizacion')return value==='true'?'Sí':value==='false'?'No':value;if(key.endsWith('Utc')&&value!=='—'){const d=new Date(value);if(Number.isFinite(d.getTime()))return new Intl.DateTimeFormat('es-CO',{dateStyle:'medium',timeStyle:'medium'}).format(d);}return value;}
interface Change { key:string; before:string; after:string; }
export function auditChanges(entry:AuditEntry):Change[]{
 try{const before:Record<string,unknown>=entry.valoresAnteriores?JSON.parse(entry.valoresAnteriores):{};const after:Record<string,unknown>=entry.valoresNuevos?JSON.parse(entry.valoresNuevos):{};
 return Array.from(new Set([...Object.keys(before),...Object.keys(after)])).filter(k=>k!=='RowVersion'&&JSON.stringify(before[k])!==JSON.stringify(after[k])).map(key=>({key,before:before[key]===undefined||before[key]===null?'—':typeof before[key]==='object'?JSON.stringify(before[key]):String(before[key]),after:after[key]===undefined||after[key]===null?'—':typeof after[key]==='object'?JSON.stringify(after[key]):String(after[key])}));}catch{return [];}
}
@Component({selector:'app-organization-audit',standalone:true,imports:[BirthDateComponent,CatalogSelectComponent,SortHeaderComponent,FormsModule,RouterLink,MatButtonModule,DatePipe,SkeletonComponent,PaginationComponent],changeDetection:ChangeDetectionStrategy.OnPush,templateUrl: './organization-audit.component.html',styleUrl: './organization-audit.component.css'})
export class OrganizationAuditComponent {
 private readonly api=inject(OrganizationManagementApi);private readonly destroy=inject(DestroyRef);readonly id=inject(ActivatedRoute).snapshot.paramMap.get('id')??'';readonly data=signal<Paged<AuditEntry>|null>(null);readonly error=signal('');readonly loading=signal(false);readonly changes=auditChanges;
 action='';entity='';actor='';from='';to='';fromTime='';toTime='';readonly entities=[{value:'Organizacion',label:'Organización'},{value:'Usuario',label:'Usuario'},{value:'Membresia',label:'Membresía'}];readonly label=auditLabel;readonly valueLabel=auditValue;sort='creadaUtc';direction:'asc'|'desc'='desc';readonly detail=signal<string|null>(null);private criteria:AuditFilter={};private readonly requests=new Subject<number>();
 constructor(){this.requests.pipe(switchMap(p=>{this.loading.set(true);return this.api.audit(this.id,p,this.criteria,this.pageSize).pipe(catchError(err=>{this.error.set(problemMessage(err));return EMPTY;}),finalize(()=>this.loading.set(false)));}),takeUntilDestroyed(this.destroy)).subscribe(r=>this.data.set(r));this.page(1);timer(60_000,60_000).pipe(takeUntilDestroyed(this.destroy)).subscribe(()=>{if(!this.loading()&&document.visibilityState==='visible')this.requests.next(this.data()?.pagina??1);});}
 sortBy(field:string):void{this.direction=this.sort===field&&this.direction==='asc'?'desc':'asc';this.sort=field;this.apply();}
 reset():void{this.action=this.entity=this.actor=this.from=this.to=this.fromTime=this.toTime='';this.sort='creadaUtc';this.direction='desc';this.apply();}
 pageSize=readPageSize('audit');
 resize(size:number):void{if(!validPageSize(size))return;this.pageSize=size;writePageSize('audit',size);this.page(1);}
 page(p:number):void{this.error.set('');this.requests.next(p);}
 apply():void{const from=auditDate(this.from,this.fromTime,false),to=auditDate(this.to,this.toTime,true);if((this.from&&!from)||(this.to&&!to)||(!this.from&&this.fromTime)||(!this.to&&this.toTime)){this.error.set('Indica fechas y horas válidas.');return;}if(from&&to&&from>to){this.error.set('El rango de fechas es inválido.');return;}this.criteria={ordenCampo:this.sort,ordenDireccion:this.direction,accion:Object.entries(labels).find(([key,label])=>key===key.toUpperCase()&&label.toLocaleLowerCase('es')===this.action.trim().toLocaleLowerCase('es'))?.[0]??this.action.trim(),entidad:this.entity,actorNombre:this.actor.trim()||undefined,desdeUtc:from,hastaUtc:to};this.page(1);}
}
