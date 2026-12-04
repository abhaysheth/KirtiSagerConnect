import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from './services/auth.service';

@Component({
  standalone: true,
  template: `<main class="auth-container"><section class="auth-card">
    <h1>Unable to connect</h1>
    <p>Check your connection and try again to restore your session.</p>
    <button class="btn btn-primary" [disabled]="busy()" (click)="retry()">Try again</button>
  </section></main>`,
})
export class ConnectionComponent {
  private auth = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  busy = signal(false);
  async retry() {
    this.busy.set(true);
    await this.auth.initializeSession();
    this.busy.set(false);
    if (!this.auth.sessionUnavailable()) {
      const destination = this.route.snapshot.queryParamMap.get('returnUrl');
      await this.router.navigateByUrl(destination?.startsWith('/') && !destination.startsWith('//') ? destination : '/dashboard');
    }
  }
}
