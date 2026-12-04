import { Routes } from '@angular/router';
import { authGuard, noAuthGuard } from './core/guards/auth.guard';
import { RegisterComponent } from './features/auth/register/register.component';
import { LoginComponent } from './features/auth/login/login.component';
import { OtpVerificationComponent } from './features/auth/otp-verification/otp-verification.component';
import { HomeDashboardComponent } from './features/dashboard/home-dashboard.component';
import { ProfileComponent } from './features/profile/profile.component';

const directoryRoutes: Routes = ['businesses', 'vendors'].flatMap((kind) => [
  ...['new', ...(kind === 'businesses' ? [':id/edit'] : [])].map((path) => ({
    path: kind + '/' + path,
    canActivate: [authGuard],
    data: { kind },
    loadComponent: () =>
      import('./features/directory/directory-form.component').then((m) => m.DirectoryFormComponent),
  })),
  ...[
    ['mine', 'mine'],
    [':id', 'detail'],
    ['', 'list'],
  ].map(([path, mode]) => ({
    path: path ? kind + '/' + path : kind,
    canActivate: [authGuard],
    data: { kind, mode },
    loadComponent: () =>
      import('./features/directory/directory.component').then((m) => m.DirectoryComponent),
  })),
]);

export const routes: Routes = [
  {
    path: 'connection',
    loadComponent: () => import('./core/connection.component').then((m) => m.ConnectionComponent),
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'register', component: RegisterComponent, canActivate: [noAuthGuard] },
  { path: 'login', component: LoginComponent, canActivate: [noAuthGuard] },
  { path: 'verify-otp', component: OtpVerificationComponent, canActivate: [noAuthGuard] },
  { path: 'dashboard', component: HomeDashboardComponent, canActivate: [authGuard] },
  { path: 'profile', component: ProfileComponent, canActivate: [authGuard] },
  ...directoryRoutes,
  ...['notices', 'events', 'carpool'].flatMap((kind) => [
    ...['new', ':id/edit'].map((path) => ({
      path: kind + '/' + path,
      canActivate: [authGuard],
      data: { kind },
      loadComponent: () =>
        import('./features/activities/activity-form.component').then(
          (m) => m.ActivityFormComponent,
        ),
    })),
    ...['manage', 'mine', 'attending', ''].map((mode) => ({
      path: kind + (mode ? '/' + mode : ''),
      canActivate: [authGuard],
      data: { kind, mode: mode || 'list' },
      loadComponent: () =>
        import('./features/activities/activity.component').then((m) => m.ActivityComponent),
    })),
    {
      path: kind + '/:id',
      canActivate: [authGuard],
      data: { kind, mode: 'detail' },
      loadComponent: () =>
        import('./features/activities/activity.component').then((m) => m.ActivityComponent),
    },
  ]),
  ...['new', ':id/edit'].map((path) => ({
    path: 'community/' + path,
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/community/community-form.component').then((m) => m.CommunityFormComponent),
  })),
  ...[
    ['mine', 'mine'],
    [':id', 'detail'],
    ['', 'list'],
  ].map(([path, mode]) => ({
    path: path ? 'community/' + path : 'community',
    canActivate: [authGuard],
    data: { mode },
    loadComponent: () =>
      import('./features/community/community.component').then((m) => m.CommunityComponent),
  })),
  ...['new', ':id/edit'].map((path) => ({
    path: 'marketplace/' + path,
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/marketplace/marketplace-form.component').then(
        (m) => m.MarketplaceFormComponent,
      ),
  })),
  ...[
    ['mine', 'mine'],
    [':id', 'detail'],
    ['', 'list'],
  ].map(([path, mode]) => ({
    path: path ? 'marketplace/' + path : 'marketplace',
    canActivate: [authGuard],
    data: { mode },
    loadComponent: () =>
      import('./features/marketplace/marketplace.component').then((m) => m.MarketplaceComponent),
  })),
  { path: '**', redirectTo: 'dashboard' },
];
