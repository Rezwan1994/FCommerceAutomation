import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { InboxHubService } from '../services/inbox-hub.service';

interface NavSection {
  label: string;
  items: { label: string; route: string; icon: string }[];
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="flex h-screen overflow-hidden bg-slate-50">
      <!-- Sidebar -->
      <aside class="w-64 shrink-0 bg-slate-900 text-slate-100 flex flex-col border-r border-slate-800">
        <div class="px-5 py-4 border-b border-slate-800">
          <div class="flex items-center gap-2.5">
            <img src="qareebai-logo.jpg" alt="QareebAI" class="h-9 w-9 rounded-xl object-cover bg-white p-0.5 shadow-sm shrink-0" />
            <div>
              <div class="font-bold text-white leading-tight tracking-tight">QareebAI</div>
              <div class="text-[11px] text-emerald-400 font-medium">F-Commerce Automation</div>
            </div>
          </div>

          <!-- Workspace Switcher -->
          <div class="mt-4">
            <label class="text-[10px] uppercase tracking-wider text-slate-400 font-semibold">Workspace</label>
            <select
              class="mt-1 w-full rounded-lg bg-slate-800 border border-slate-700 text-sm text-white px-2.5 py-1.5 focus:outline-none focus:ring-2 focus:ring-emerald-500"
              [value]="auth.activeWorkspace()?.id"
              (change)="onSwitchWorkspace($event)">
              @for (ws of auth.workspaces(); track ws.id) {
                <option [value]="ws.id">{{ ws.name }} ({{ ws.role }})</option>
              }
            </select>
          </div>
        </div>

        <nav class="flex-1 overflow-y-auto px-3 py-4 space-y-5">
          @for (section of navSections; track section.label) {
            <div>
              <div class="px-3 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
                {{ section.label }}
              </div>
              <div class="space-y-0.5">
                @for (item of section.items; track item.route) {
                  <a
                    [routerLink]="item.route"
                    routerLinkActive="bg-emerald-600/20 text-emerald-300 border-emerald-500/40"
                    class="flex items-center gap-2.5 px-3 py-2 rounded-lg text-sm font-medium text-slate-300 hover:bg-slate-800 hover:text-white transition-colors border border-transparent">
                    <span class="text-base leading-none">{{ item.icon }}</span>
                    <span>{{ item.label }}</span>
                  </a>
                }
              </div>
            </div>
          }
          @if (auth.user()?.isPlatformSuperAdmin) {
            <div>
              <div class="px-3 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-amber-400">
                Platform Admin
              </div>
              <a
                routerLink="/admin"
                routerLinkActive="bg-amber-500/20 text-amber-300 border-amber-500/40"
                class="flex items-center gap-2.5 px-3 py-2 rounded-lg text-sm font-medium text-amber-200 hover:bg-slate-800 hover:text-white transition-colors border border-transparent">
                <span class="text-base leading-none">🛡️</span>
                <span>Pricing & Tenants</span>
              </a>
            </div>
          }
        </nav>

        <!-- Footer Status & User -->
        <div class="p-4 border-t border-slate-800 bg-slate-950/50">
          <div class="flex items-center justify-between text-xs mb-3">
            <span class="flex items-center gap-1.5 text-slate-400">
              <span class="h-2 w-2 rounded-full" [class]="hub.connected() ? 'bg-emerald-400' : 'bg-amber-400'"></span>
              {{ hub.connected() ? 'Realtime Live' : 'Connecting...' }}
            </span>
            <span class="px-1.5 py-0.5 rounded bg-slate-800 text-emerald-300 font-mono text-[10px]">gpt-5-mini</span>
          </div>
          <div class="flex items-center justify-between">
            <div class="min-w-0">
              <div class="text-sm font-medium text-white truncate">{{ auth.user()?.fullName }}</div>
              <div class="text-xs text-slate-400 truncate">{{ auth.user()?.email }}</div>
            </div>
            <button
              (click)="auth.logout()"
              class="text-xs px-2.5 py-1.5 rounded-lg bg-slate-800 hover:bg-rose-600/20 hover:text-rose-300 text-slate-300 transition-colors cursor-pointer">
              Logout
            </button>
          </div>
        </div>
      </aside>

      <!-- Main Viewport -->
      <main class="flex-1 overflow-y-auto">
        <router-outlet />
      </main>
    </div>
  `
})
export class ShellComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  readonly hub = inject(InboxHubService);
  readonly switching = signal(false);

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
  }

  ngOnDestroy(): void {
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
