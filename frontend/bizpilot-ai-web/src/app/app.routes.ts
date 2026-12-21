import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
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
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'inbox', component: InboxComponent },
      { path: 'ai-agents', component: AiAgentsComponent },
      { path: 'products', component: ProductsComponent },
      { path: 'leads', component: LeadsComponent },
      { path: 'orders', component: OrdersComponent },
      { path: 'marketing-studio', component: MarketingStudioComponent },
      { path: 'content-calendar', component: ContentCalendarComponent },
      { path: 'team', component: TeamComponent },
      { path: 'settings', component: SettingsComponent },
      { path: 'admin', component: PlatformAdminComponent }
    ]
  },
  { path: '**', redirectTo: '' }
];
