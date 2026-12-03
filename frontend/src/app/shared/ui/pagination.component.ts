import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
@Component({
  selector: 'app-pagination',
  standalone: true,
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<nav class="pagebar" aria-label="Paginación"><span aria-live="polite">Página {{page()}} @if(total() !== null){de {{pages() || 1}} · {{total()}} registros}</span><div class="controls"><label>Por página <select [value]="size()" #pageSize (change)="sizeChange.emit(+pageSize.value)" [disabled]="busy()"><option value="10">10</option><option value="20">20</option><option value="50">50</option><option value="100">100</option></select></label><button mat-stroked-button type="button" (click)="pageChange.emit(page()-1)" [disabled]="busy()||page()<=1">Anterior</button><button mat-stroked-button type="button" (click)="pageChange.emit(page()+1)" [disabled]="busy()||page()>=pages()">Siguiente</button></div></nav>`,
  styleUrl: './pagination.component.css',
})
export class PaginationComponent {
  readonly page = input.required<number>();
  readonly pages = input.required<number>();
  readonly total = input.required<number | null>();
  readonly size = input(20);
  readonly busy = input(false);
  readonly pageChange = output<number>();
  readonly sizeChange = output<number>();
}
