import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { CorporateToastComponent, ToastData } from './corporate-toast.component';
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snack = inject(MatSnackBar);
  private show(data: ToastData): void {
    const duration = data.kind === 'success' ? 4000 : 6000;
    this.snack.openFromComponent(CorporateToastComponent, {
      data: { ...data, duration },
      duration,
      horizontalPosition: 'end',
      verticalPosition: 'top',
      panelClass: ['orq-corporate-toast'],
      politeness: data.kind === 'error' ? 'assertive' : 'polite',
      announcementMessage: [data.title, data.description].filter(Boolean).join('. '),
    });
  }
  success(title: string, description?: string): void {
    this.show({ kind: 'success', title, description });
  }
  error(title: string, description?: string): void {
    this.show({ kind: 'error', title, description });
  }
  warning(title: string, description?: string): void {
    this.show({ kind: 'warning', title, description });
  }
}
