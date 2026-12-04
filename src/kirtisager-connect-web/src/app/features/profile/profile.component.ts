import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ActivityService } from '../activities/activity.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  template: `
    <div class="app-shell">
      <header class="app-header">
        <a routerLink="/dashboard" class="header-back">← Back</a>
        <span class="brand-title">Profile</span>
        <span class="header-spacer"></span>
      </header>

      <main class="main-content">
        <p><a routerLink="/marketplace/mine">My Marketplace Listings</a></p>
        <p><a routerLink="/community/mine">My Posts</a></p>
        <p><a routerLink="/events/mine">My Events</a></p>
        <p><a routerLink="/events/attending">Events I'm Attending</a></p>
        <p><a routerLink="/carpool/mine">My Rides</a></p>
        @if (canPublish()) {
          <p><a routerLink="/notices/manage">Manage Notices</a></p>
          <p><a routerLink="/events/manage">Manage Official Events</a></p>
        }
        <p><a routerLink="/businesses/mine">My professions</a></p>
        <p><a routerLink="/vendors/mine">My Vendor Recommendations</a></p>
        @if (user$ | async; as user) {
          <section class="profile-card">
            <div class="avatar-circle" aria-hidden="true">
              {{ user.fullName.charAt(0).toUpperCase() }}
            </div>

            <div class="profile-fields">
              <div class="profile-field">
                <span class="field-label">Full Name</span>
                <span class="field-value">{{ user.fullName }}</span>
              </div>

              <div class="profile-field">
                <span class="field-label">Block Number</span>
                <span class="field-value">{{ user.blockNumber }}</span>
              </div>

              <div class="profile-field">
                <span class="field-label">Flat Number</span>
                <span class="field-value">{{ user.flatNumber }}</span>
              </div>

              <div class="profile-field">
                <span class="field-label">Mobile Number</span>
                <span class="field-value" data-testid="readonly-mobile">{{
                  user.mobileNumber
                }}</span>
              </div>
            </div>

            @if (errorMessage()) {
              <div class="alert alert-error" role="alert">{{ errorMessage() }}</div>
            }

            <button
              type="button"
              class="btn btn-danger"
              (click)="requestLogout()"
              [disabled]="loggingOut()"
            >
              {{ loggingOut() ? 'Logging out...' : 'Logout' }}
            </button>
          </section>
        }

        @if (showConfirmDialog()) {
          <div
            class="modal-backdrop"
            role="dialog"
            aria-modal="true"
            aria-labelledby="logout-dialog-title"
          >
            <div class="modal-card">
              <h2 id="logout-dialog-title">Confirm Logout</h2>
              <p>Are you sure you want to logout? You will need an OTP to sign in again.</p>
              <div class="modal-actions">
                <button type="button" class="btn btn-secondary" (click)="cancelLogout()">
                  Cancel
                </button>
                <button
                  type="button"
                  class="btn btn-danger"
                  (click)="confirmLogout()"
                  [disabled]="loggingOut()"
                >
                  {{ loggingOut() ? 'Logging out...' : 'Logout' }}
                </button>
              </div>
            </div>
          </div>
        }
      </main>

      <nav class="bottom-nav" aria-label="Main Navigation">
        <a routerLink="/dashboard" routerLinkActive="active" class="nav-item">
          <span class="nav-icon" aria-hidden="true">🏠</span>
          <span>Home</span>
        </a>
        <a routerLink="/profile" routerLinkActive="active" class="nav-item">
          <span class="nav-icon" aria-hidden="true">👤</span>
          <span>Profile</span>
        </a>
      </nav>
    </div>
  `,
})
export class ProfileComponent {
  readonly canPublish = signal(false);
  constructor() {
    inject(ActivityService)
      .summary()
      .subscribe({
        next: (summary) => this.canPublish.set(summary.canPublishNotices),
        error: () => this.canPublish.set(false),
      });
  }
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly user$ = this.authService.currentUser$;
  readonly showConfirmDialog = signal(false);
  readonly loggingOut = signal(false);
  readonly errorMessage = signal<string | null>(null);

  requestLogout(): void {
    this.showConfirmDialog.set(true);
  }

  cancelLogout(): void {
    this.showConfirmDialog.set(false);
  }

  confirmLogout(): void {
    if (this.loggingOut()) return;

    this.loggingOut.set(true);
    this.errorMessage.set(null);

    this.authService.logout().subscribe({
      next: () => {
        this.loggingOut.set(false);
        this.showConfirmDialog.set(false);
        this.router.navigate(['/login']);
      },
      error: () => {
        this.loggingOut.set(false);
        this.showConfirmDialog.set(false);
        this.errorMessage.set('Could not complete logout. Please try again.');
      },
    });
  }
}
