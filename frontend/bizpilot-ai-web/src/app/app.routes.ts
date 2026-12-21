import { Routes } from '@angular/router';
import { authGuard, superAdminGuard } from './core/guards/auth.guard';
import { ShellComponent } from './core/layout/shell.component';

export const routes: Routes = [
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
