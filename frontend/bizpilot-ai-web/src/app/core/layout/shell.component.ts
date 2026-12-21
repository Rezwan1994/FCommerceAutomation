import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { InboxHubService } from '../services/inbox-hub.service';
import { GuidedTourService } from '../services/guided-tour.service';
import { WelcomeOnboardingModalComponent } from '../components/welcome-onboarding-modal.component';

interface NavSection {
  label: string;
  items: { label: string; route: string; icon: string }[];
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, WelcomeOnboardingModalComponent],
  template: `
    <div class="flex flex-col lg:flex-row h-screen overflow-hidden bg-slate-50">
      <!-- Mobile / Tablet Top Navbar (< lg) -->
      <header class="lg:hidden shrink-0 h-14 px-4 bg-[#0B1938] text-white flex items-center justify-between border-b border-slate-800/80 z-30">
        <div class="flex items-center gap-2.5 min-w-0">
          <button
            type="button"
            (click)="mobileMenuOpen.set(true)"
            aria-label="Open navigation"
            class="p-2 -ml-1 rounded-xl text-slate-200 hover:bg-white/10 active:bg-white/15 transition-colors cursor-pointer">
            <svg class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
              <path stroke-linecap="round" stroke-linejoin="round" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </button>
          <img src="qareebai-logo.jpg" alt="QareebAI" class="h-8 w-8 rounded-lg object-cover bg-white p-0.5 shrink-0" />
          <div class="min-w-0">
            <div class="font-bold text-sm leading-tight truncate">QareebAI</div>
            <div class="text-[10px] text-cyan-300 truncate">{{ auth.activeWorkspace()?.name }}</div>
          </div>
        </div>

        <div class="flex items-center gap-2">
          <button
            type="button"
            (click)="tour.openWelcomeModal()"
            class="inline-flex items-center gap-1 text-[11px] font-semibold px-2.5 py-1 rounded-full bg-gradient-to-r from-amber-200/20 to-cyan-300/20 border border-cyan-300/30 text-cyan-100 hover:bg-white/15 transition cursor-pointer">
            <span>✨</span>
            <span>Guide</span>
          </button>
          <span class="inline-flex items-center gap-1.5 text-[11px] px-2 py-1 rounded-full bg-white/10 text-slate-200">
            <span class="h-1.5 w-1.5 rounded-full" [class]="hub.connected() ? 'bg-cyan-400' : 'bg-amber-400'"></span>
            {{ hub.connected() ? 'Live' : '...' }}
          </span>
        </div>
      </header>

      <!-- Mobile Backdrop -->
      @if (mobileMenuOpen()) {
        <div
          (click)="mobileMenuOpen.set(false)"
          class="fixed inset-0 bg-slate-950/60 backdrop-blur-[1px] z-40 lg:hidden">
        </div>
      }

      <!-- Sidebar (Drawer on mobile/tablet, Static on desktop) -->
      <aside
        class="fixed inset-y-0 left-0 z-50 w-68 lg:w-64 shrink-0 bg-gradient-to-b from-[#0B1938] via-[#0D1E42] to-[#08132B] text-slate-100 flex flex-col border-r border-slate-800/80 transition-transform duration-200 ease-out lg:static lg:translate-x-0"
        [class]="mobileMenuOpen() ? 'translate-x-0 shadow-2xl' : '-translate-x-full'">
        <div class="px-5 py-4 border-b border-white/10">
          <div class="flex items-center justify-between gap-2">
            <div class="flex items-center gap-2.5">
              <img src="qareebai-logo.jpg" alt="QareebAI" class="h-9 w-9 rounded-xl object-cover bg-white p-0.5 shadow-sm shrink-0" />
              <div>
                <div class="font-bold text-white leading-tight tracking-tight">QareebAI</div>
                <div class="text-[11px] bg-gradient-to-r from-cyan-300 to-blue-300 bg-clip-text text-transparent font-semibold">F-Commerce Automation</div>
              </div>
            </div>
            <button
              type="button"
              (click)="mobileMenuOpen.set(false)"
              aria-label="Close navigation"
              class="lg:hidden p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 cursor-pointer">
              ✕
            </button>
          </div>

          <!-- Workspace Switcher -->
          <div class="mt-4" data-tour="workspace-switcher">
            <label class="text-[10px] uppercase tracking-wider text-slate-400 font-semibold">Workspace</label>
            <select
              class="mt-1 w-full rounded-xl bg-white/10 border border-white/15 text-sm text-white px-2.5 py-2 focus:outline-none focus:ring-2 focus:ring-cyan-400"
              [value]="auth.activeWorkspace()?.id"
              (change)="onSwitchWorkspace($event)">
              @for (ws of auth.workspaces(); track ws.id) {
                <option class="text-slate-900" [value]="ws.id">{{ ws.name }} ({{ ws.role }})</option>
              }
            </select>
          </div>
        </div>

        <nav class="flex-1 overflow-y-auto px-3 py-4 space-y-5" data-tour="sidebar-nav">
          @for (section of navSections; track section.label) {
            <div>
              <div class="px-3 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-slate-400/90">
                {{ section.label }}
              </div>
              <div class="space-y-0.5">
                @for (item of section.items; track item.route) {
                  <a
                    [routerLink]="item.route"
                    [attr.data-tour]="'nav-' + item.route.slice(1)"
                    (click)="mobileMenuOpen.set(false)"
                    routerLinkActive="bg-gradient-to-r from-blue-600/35 to-cyan-500/20 text-white border-cyan-400/40 shadow-xs"
                    class="flex items-center gap-2.5 px-3 py-2.5 lg:py-2 rounded-xl text-sm font-medium text-slate-300 hover:bg-white/8 hover:text-white transition-all border border-transparent">
                    <span class="text-base leading-none">{{ item.icon }}</span>
                    <span>{{ item.label }}</span>
                  </a>
                }
              </div>
            </div>
          }
          @if (auth.user()?.isPlatformSuperAdmin) {
            <div>
              <div class="px-3 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-cyan-300">
                Platform Admin
              </div>
              <a
                routerLink="/admin"
                (click)="mobileMenuOpen.set(false)"
                routerLinkActive="bg-gradient-to-r from-blue-600/35 to-cyan-500/20 text-white border-cyan-400/40"
                class="flex items-center gap-2.5 px-3 py-2.5 lg:py-2 rounded-xl text-sm font-medium text-cyan-100 hover:bg-white/8 hover:text-white transition-all border border-transparent">
                <span class="text-base leading-none">🛡️</span>
                <span>Pricing & Tenants</span>
              </a>
            </div>
          }
        </nav>

        <!-- Footer Status & User -->
        <div class="p-4 border-t border-white/10 bg-slate-950/40 space-y-3">
          <button
            type="button"
            (click)="mobileMenuOpen.set(false); tour.openWelcomeModal()"
            class="w-full flex items-center justify-center gap-2 px-3 py-2 rounded-xl bg-gradient-to-r from-amber-400/15 via-cyan-400/15 to-blue-500/20 hover:from-amber-400/25 hover:to-blue-500/30 border border-cyan-400/25 text-xs font-semibold text-cyan-100 transition cursor-pointer">
            <span>✨</span>
            <span>Quick Start & Guide Tour</span>
          </button>
          <div class="flex items-center justify-between text-xs">
            <span class="flex items-center gap-1.5 text-slate-300">
              <span class="h-2 w-2 rounded-full" [class]="hub.connected() ? 'bg-cyan-400' : 'bg-amber-400'"></span>
              {{ hub.connected() ? 'Realtime Live' : 'Connecting...' }}
            </span>
            <span class="px-2 py-0.5 rounded-md bg-blue-500/20 border border-blue-400/30 text-cyan-200 font-mono text-[10px]">gpt-5-mini</span>
          </div>
          <div class="flex items-center justify-between gap-2">
            <div class="min-w-0">
              <div class="text-sm font-semibold text-white truncate">{{ auth.user()?.fullName }}</div>
              <div class="text-xs text-slate-400 truncate">{{ auth.user()?.email }}</div>
            </div>
            <button
              (click)="auth.logout()"
              class="shrink-0 text-xs px-2.5 py-1.5 rounded-lg bg-white/10 hover:bg-rose-500/25 hover:text-rose-200 text-slate-200 transition-colors cursor-pointer">
              Logout
            </button>
          </div>
        </div>
      </aside>

      <!-- Main Viewport -->
      <main class="flex-1 overflow-y-auto min-w-0">
        <router-outlet />
      </main>

      <!-- First-time Welcome & Interactive Onboarding Modal -->
      <app-welcome-onboarding-modal />
    </div>
  `
})
export class ShellComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  readonly hub = inject(InboxHubService);
  readonly tour = inject(GuidedTourService);
  readonly switching = signal(false);
  readonly mobileMenuOpen = signal(false);

  readonly navSections: NavSection[] = [
    {
      label: 'Workspace',
      items: [
        { label: 'Dashboard', route: '/dashboard', icon: '📊' },
        { label: 'Unified Inbox', route: '/inbox', icon: '💬' }
      ]
    },
    {
      label: 'Intelligence',
      items: [
        { label: 'AI Agent & KB', route: '/ai-agents', icon: '🤖' }
      ]
    },
    {
      label: 'Sales & Inventory',
      items: [
        { label: 'Products & Stock', route: '/products', icon: '📦' },
        { label: 'Leads CRM', route: '/leads', icon: '🎯' },
        { label: 'Orders', route: '/orders', icon: '🧾' }
      ]
    },
    {
      label: 'Marketing',
      items: [
        { label: 'AI Marketing Studio', route: '/marketing-studio', icon: '✨' },
        { label: 'Content Calendar', route: '/content-calendar', icon: '📅' }
      ]
    },
    {
      label: 'Administration',
      items: [
        { label: 'Team & RBAC', route: '/team', icon: '👥' },
        { label: 'Settings & Meta', route: '/settings', icon: '⚙️' }
      ]
    }
  ];

  ngOnInit(): void {
    this.hub.connect();
    this.tour.maybeShowWelcomeOnFirstVisit();
  }

  ngOnDestroy(): void {
    this.tour.destroyActiveTour();
    this.hub.disconnect();
  }

  onSwitchWorkspace(event: Event): void {
    const id = (event.target as HTMLSelectElement).value;
    if (!id || id === this.auth.activeWorkspace()?.id) return;
    this.switching.set(true);
    this.auth.switchWorkspace(id).subscribe({
      next: () => {
        this.switching.set(false);
        window.location.reload();
      },
      error: () => this.switching.set(false)
    });
  }
}
