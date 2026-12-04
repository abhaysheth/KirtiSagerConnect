import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ActivityService, DashboardSummary } from '../activities/activity.service';

@Component({
  selector: 'app-home-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  template: `
    <div class="app-shell">
      <header class="app-header">
        <div class="header-brand">
          <span class="brand-badge" aria-hidden="true">KC</span>
          <span class="brand-title">Kirtisagar Connect</span>
        </div>
        <a routerLink="/profile" class="profile-chip" aria-label="Go to Profile">
          <span aria-hidden="true">👤</span>
        </a>
      </header>

      <main class="main-content">
        @if (user$ | async; as user) {
          <section class="welcome-card">
            <p class="welcome-greeting">Welcome back,</p>
            <h1 class="welcome-name">{{ user.fullName }}</h1>
            <div class="residence-badge">
              <span>Block {{ user.blockNumber }}</span>
              <span class="dot" aria-hidden="true">•</span>
              <span>Flat {{ user.flatNumber }}</span>
            </div>
          </section>
        }

        <section class="society-summary" aria-label="Society updates">
          <div class="summary-heading">
            <div>
              <span class="summary-eyebrow">YOUR COMMUNITY, AT A GLANCE</span>
              <h2>What's happening</h2>
            </div>
            <a routerLink="/notices" class="unread-pill"
              >{{ summary()?.unreadNoticeCount ?? '—' }} unread notices</a
            >
          </div>
          @if (summaryError()) {
            <p class="summary-message" role="status">
              Updates could not load.
              <button class="btn btn-secondary" (click)="loadSummary()">Retry updates</button>
            </p>
          }
          <div class="summary-grid">
            <article class="summary-card notice-summary">
              <span class="summary-eyebrow">SOCIETY NOTICE</span>
              @if (summary()?.importantNotice; as notice) {
                <span class="summary-priority" [class.urgent]="notice.priority === 'Urgent'">{{
                  notice.priority
                }}</span>
                <h3>
                  <a [routerLink]="['/notices', notice.id]">{{ notice.title }}</a>
                </h3>
                <p>{{ notice.publishedAt | date: 'd MMM, h:mm a' : '+0530' }} IST</p>
              } @else {
                <h3>Stay informed</h3>
                <p>
                  {{
                    summary() ? 'No important announcements right now.' : 'Loading society updates…'
                  }}
                </p>
              }
              <a routerLink="/notices">View all notices →</a>
            </article>
            <article class="summary-card event-summary">
              <span class="summary-eyebrow">UP NEXT</span>
              @if (summary()?.upcomingEvent; as event) {
                <h3>
                  <a [routerLink]="['/events', event.id]">{{ event.title }}</a>
                </h3>
                <p>
                  {{ event.startsAt | date: 'EEE, d MMM · h:mm a' : '+0530' }} IST<br />{{
                    event.venue
                  }}
                </p>
              } @else {
                <h3>Make time for neighbours</h3>
                <p>
                  {{
                    summary()
                      ? 'No upcoming events yet. Start something together.'
                      : 'Loading upcoming events…'
                  }}
                </p>
              }
              <a routerLink="/events">Explore events →</a>
            </article>
          </div>
        </section>

        <section class="modules-section" aria-label="Society Modules">
          <h2 class="section-title">Society Services</h2>
          <div class="modules-grid">
            <a class="module-card" routerLink="/businesses"><h3>Resident profession</h3></a>
            <a class="module-card" routerLink="/vendors"><h3>Trusted Vendors</h3></a>
            <a class="module-card" routerLink="/marketplace"><h3>Resident Marketplace</h3></a>
            <a class="module-card" routerLink="/community"><h3>Community</h3></a>
            <a class="module-card" routerLink="/notices"><h3>Society Notices</h3></a>
            <a class="module-card" routerLink="/events"><h3>Society Events</h3></a>
            <a class="module-card" routerLink="/carpool"><h3>Carpool</h3></a>
            @for (mod of modules; track mod.title) {
              <div class="module-card">
                <span class="module-icon" aria-hidden="true">{{ mod.icon }}</span>
                <h3 class="module-title">{{ mod.title }}</h3>
                <span class="coming-soon">Coming Soon</span>
              </div>
            }
          </div>
        </section>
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
  styles: [
    `
      .society-summary {
        margin: 28px 0;
      }
      .summary-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 16px;
        margin-bottom: 16px;
      }
      .summary-heading h2 {
        margin: 5px 0;
      }
      .summary-eyebrow {
        font-size: 0.72rem;
        font-weight: 700;
        letter-spacing: 0.07em;
        color: #50657d;
      }
      .unread-pill {
        padding: 8px 12px;
        border-radius: 20px;
        background: #e5effc;
        color: #145ca1;
        text-decoration: none;
        font-size: 0.85rem;
        white-space: nowrap;
      }
      .summary-grid {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 16px;
      }
      .summary-card {
        padding: 22px;
        border: 1px solid #dbe5ef;
        border-radius: 18px;
        background: white;
        position: relative;
        min-width: 0;
      }
      .notice-summary {
        border-top: 4px solid #1976d2;
      }
      .event-summary {
        border-top: 4px solid #36877c;
      }
      .summary-card h3 {
        font-size: 1.15rem;
        line-height: 1.4;
        margin: 14px 0 8px;
        overflow-wrap: anywhere;
      }
      .summary-card h3 a {
        color: #162b44;
        text-decoration: none;
      }
      .summary-card p {
        color: #5c6c80;
        line-height: 1.6;
        font-size: 0.9rem;
        min-height: 40px;
      }
      .summary-card > a {
        color: #1764b3;
        font-weight: 600;
        font-size: 0.9rem;
        text-decoration: none;
      }
      .summary-priority {
        float: right;
        padding: 4px 8px;
        border-radius: 12px;
        background: #fff4d9;
        color: #805100;
        font-size: 0.7rem;
      }
      .summary-priority.urgent {
        background: #fff0ef;
        color: #9c2424;
      }
      .module-card {
        text-decoration: none;
        color: #172d48;
      }
      .module-card h3 {
        font-family: inherit;
      }
      .summary-message {
        color: #76511c;
      }
      @media (max-width: 600px) {
        .summary-grid {
          grid-template-columns: 1fr;
        }
        .summary-heading {
          align-items: flex-start;
          flex-direction: column;
        }
        .summary-card {
          padding: 20px;
        }
      }
    `,
  ],
})
export class HomeDashboardComponent {
  private readonly authService = inject(AuthService);
  readonly user$ = this.authService.currentUser$;
  private readonly activityService = inject(ActivityService);
  readonly summary = signal<DashboardSummary | null>(null);
  readonly summaryError = signal(false);
  constructor() {
    this.loadSummary();
  }
  loadSummary() {
    this.summaryError.set(false);
    this.activityService
      .summary()
      .subscribe({
        next: (value) => this.summary.set(value),
        error: () => this.summaryError.set(true),
      });
  }

  readonly modules = [
    { icon: '🔧', title: 'Maintenance' },
    { icon: '👥', title: 'Visitors' },
    { icon: '🏢', title: 'Facilities' },
  ];
}
