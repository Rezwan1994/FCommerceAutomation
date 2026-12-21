import { Routes } from '@angular/router';
import { authGuard, superAdminGuard } from './core/guards/auth.guard';
import { ShellComponent } from './core/layout/shell.component';

import { LoginComponent } from './features/auth/login.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { InboxComponent } from './features/inbox/inbox.component';
import { AiAgentsComponent } from './features/ai-agents/ai-agents.component';
import { ProductsComponent } from './features/products/products.component';
import { LeadsComponent } from './features/leads/leads.component';
import { OrdersComponent } from './features/orders/orders.component';
import { MarketingStudioComponent } from './features/marketing-studio/marketing-studio.component';
import { ContentCalendarComponent } from './features/content-calendar/content-calendar.component';
import { TeamComponent } from './features/team/team.component';
import { SettingsComponent } from './features/settings/settings.component';
import { LandingComponent } from './features/landing/landing.component';
import { PlatformAdminComponent } from './features/admin/platform-admin.component';
import { LegalPageComponent } from './features/legal/legal-page.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', component: LandingComponent },
  { path: 'login', component: LoginComponent },
  { path: 'privacy-policy', component: LegalPageComponent, data: { page: 'privacy' } },
  { path: 'privacy', redirectTo: 'privacy-policy', pathMatch: 'full' },
  { path: 'terms', component: LegalPageComponent, data: { page: 'terms' } },
  { path: 'data-deletion', component: LegalPageComponent, data: { page: 'deletion' } },

  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./features/landing/landing.component').then((m) => m.LandingComponent)
  },
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent)
  },

  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
      },
      {
        path: 'inbox',
        loadComponent: () => import('./features/inbox/inbox.component').then((m) => m.InboxComponent)
      },
      {
        path: 'ai-agents',
        loadComponent: () => import('./features/ai-agents/ai-agents.component').then((m) => m.AiAgentsComponent)
      },
      {
        path: 'products',
        loadComponent: () => import('./features/products/products.component').then((m) => m.ProductsComponent)
      },
      {
        path: 'leads',
        loadComponent: () => import('./features/leads/leads.component').then((m) => m.LeadsComponent)
      },
      {
        path: 'orders',
        loadComponent: () => import('./features/orders/orders.component').then((m) => m.OrdersComponent)
      },
      {
        path: 'marketing-studio',
        loadComponent: () => import('./features/marketing-studio/marketing-studio.component').then((m) => m.MarketingStudioComponent)
      },
      {
        path: 'content-calendar',
        loadComponent: () => import('./features/content-calendar/content-calendar.component').then((m) => m.ContentCalendarComponent)
      },
      {
        path: 'team',
        loadComponent: () => import('./features/team/team.component').then((m) => m.TeamComponent)
      },
      {
        path: 'settings',
        loadComponent: () => import('./features/settings/settings.component').then((m) => m.SettingsComponent)
      },
      {
        path: 'admin',
        canActivate: [superAdminGuard],
        loadComponent: () => import('./features/admin/platform-admin.component').then((m) => m.PlatformAdminComponent)
      }
    ]
  },
  { path: '**', redirectTo: '' }
];
