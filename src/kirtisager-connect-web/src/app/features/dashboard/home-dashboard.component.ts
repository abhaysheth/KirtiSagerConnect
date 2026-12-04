import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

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

        <section class="modules-section" aria-label="Society Modules">
          <h2 class="section-title">Society Services</h2>
          <div class="modules-grid">
            <a class="module-card" routerLink="/businesses"><h3>Resident profession</h3></a>
            <a class="module-card" routerLink="/vendors"><h3>Trusted Vendors</h3></a>
            <a class="module-card" routerLink="/marketplace"><h3>Resident Marketplace</h3></a>
            <a class="module-card" routerLink="/community"><h3>Community</h3></a>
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
})
export class HomeDashboardComponent {
  private readonly authService = inject(AuthService);
  readonly user$ = this.authService.currentUser$;

  readonly modules = [
    { icon: '📢', title: 'Notices' },
    { icon: '🔧', title: 'Maintenance' },
    { icon: '👥', title: 'Visitors' },
    { icon: '🏢', title: 'Facilities' },
  ];
}
