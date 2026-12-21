import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import { ConnectedChannel, MetaPendingSelection } from '../../core/models/api.models';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [FormsModule, DatePipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 w-full space-y-6">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900">Workspace Settings & Meta Integrations</h1>
          <p class="text-xs sm:text-sm text-slate-500">Connect Facebook Pages securely (AES-256-GCM encrypted tokens, never exposed to frontend)</p>
        </div>
        <button
          type="button"
          (click)="tour.startTour('settings')"
          class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-amber-50 via-sky-50 to-cyan-50 hover:from-amber-100/80 hover:to-cyan-100/80 border border-cyan-200/80 text-slate-800 text-sm font-semibold shadow-2xs transition cursor-pointer">
          <span>✨</span>
          <span>Guide Tour</span>
        </button>
      </div>

      <!-- Facebook Page Connections -->
      <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 sm:p-6 space-y-4">
        <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div>
            <h2 class="font-bold text-slate-900">Connected Facebook Pages</h2>
            <p class="text-xs text-slate-500">Webhook endpoint: <code class="bg-slate-100 px-1.5 py-0.5 rounded">/api/v1/webhooks/meta/messenger</code></p>
          </div>
          <button (click)="startMetaOAuth()" data-tour="settings-meta-oauth" class="self-start sm:self-auto px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-xs font-semibold shadow-xs cursor-pointer transition">
            Connect via Meta OAuth
          </button>
        </div>

        @if (oauthSuccess()) {
          <div class="p-3 rounded-xl bg-blue-50 border border-blue-200 text-blue-800 text-xs font-medium">
            {{ oauthSuccess() }}
          </div>
        }
        @if (oauthError()) {
          <div class="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
            {{ oauthError() }}
          </div>
        }

        <div class="divide-y divide-slate-200 border border-slate-200 rounded-xl overflow-hidden" data-tour="settings-channels">
          @for (ch of channels(); track ch.id) {
            <div class="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 bg-white">
              <div class="min-w-0">
                <div class="font-semibold text-sm text-slate-900">{{ ch.accountName }}</div>
                <div class="text-xs text-slate-500 font-mono break-all">
                  Page ID: {{ ch.externalAccountId }} · Webhook: {{ ch.webhookSubscribed ? 'Subscribed' : 'Not Subscribed' }} · Connected {{ ch.connectedAt | date:'mediumDate' }}
                </div>
              </div>
              <div class="flex items-center gap-2 shrink-0">
                <span class="px-2.5 py-0.5 rounded-full text-xs font-semibold"
                  [class]="ch.connectionStatus === 'Connected' ? 'bg-blue-100 text-blue-800' : 'bg-rose-100 text-rose-800'">
                  {{ ch.connectionStatus }}
                </span>
                @if (ch.connectionStatus === 'Connected') {
                  <button (click)="disconnect(ch.id)" class="text-xs text-rose-600 hover:underline cursor-pointer">Disconnect</button>
                }
              </div>
            </div>
          } @empty {
            <div class="p-6 text-center text-sm text-slate-400">No Facebook Pages connected yet.</div>
          }
        </div>

        <!-- Direct Page Token Connect (for dev/staging setup) -->
        <div class="pt-4 border-t border-slate-200 space-y-3" data-tour="settings-manual">
          <div class="text-xs font-bold uppercase text-slate-500">Connect Page Manually (Dev / Sandbox Token)</div>
          @if (error()) {
            <div class="text-xs text-rose-700 bg-rose-50 p-2 rounded-lg">{{ error() }}</div>
          }
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <input [(ngModel)]="pageForm.externalPageId" placeholder="Facebook Page ID" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            <input [(ngModel)]="pageForm.pageName" placeholder="Page Display Name" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            <input [(ngModel)]="pageForm.accessToken" type="password" placeholder="Page Access Token (or DEMO_TOKEN)" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            <button (click)="connectManual()" class="rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-sm font-semibold px-4 py-2 cursor-pointer transition">
              + Connect Page
            </button>
          </div>
        </div>
      </div>

      <!-- Workspace Profile -->
      @if (auth.activeWorkspace(); as ws) {
        <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 sm:p-6 space-y-4">
          <h2 class="font-bold text-slate-900">Workspace Configuration</h2>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
            <div>
              <div class="text-xs text-slate-500">Workspace Name</div>
              <div class="font-semibold text-slate-900 mt-0.5">{{ ws.name }}</div>
            </div>
            <div>
              <div class="text-xs text-slate-500">Currency & Timezone</div>
              <div class="font-semibold text-slate-900 mt-0.5">{{ ws.currency }} · {{ ws.timeZone }}</div>
            </div>
            <div>
              <div class="text-xs text-slate-500">Your Role</div>
              <div class="font-semibold text-blue-700 mt-0.5">{{ ws.role }}</div>
            </div>
          </div>
        </div>
      }
    </div>

    <!-- Facebook Page Selection Modal (after Meta OAuth returns multiple pages) -->
    @if (pendingSelection(); as sel) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-xs flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
          <div>
            <h2 class="font-bold text-slate-900 text-lg">Choose Facebook Page(s) to Connect</h2>
            <p class="text-xs text-slate-500 mt-1">
              Your plan allows <strong>{{ sel.maxChannels }}</strong> connected page(s) ({{ sel.currentlyConnected }} currently active). Select which page you want to connect:
            </p>
          </div>

          <div class="divide-y divide-slate-200 border border-slate-200 rounded-xl overflow-hidden max-h-64 overflow-y-auto">
            @for (p of sel.pages; track p.pageId) {
              <label class="flex items-center justify-between p-3.5 hover:bg-slate-50 cursor-pointer">
                <div>
                  <div class="font-semibold text-sm text-slate-900">{{ p.name }}</div>
                  <div class="text-xs text-slate-400 font-mono">ID: {{ p.pageId }}</div>
                </div>
                <div class="flex items-center gap-2">
                  @if (p.alreadyConnectedHere) {
                    <span class="text-[11px] px-2 py-0.5 rounded-full bg-blue-100 text-blue-700 font-semibold">Connected</span>
                  }
                  <input
                    type="checkbox"
                    [checked]="selectedPageIds().includes(p.pageId)"
                    (change)="toggleSelectedPage(p.pageId)"
                    class="h-4 w-4 accent-blue-600" />
                </div>
              </label>
            }
          </div>

          @if (selectionError()) {
            <div class="text-xs text-rose-700 bg-rose-50 p-2.5 rounded-lg">{{ selectionError() }}</div>
          }

          <div class="flex justify-end gap-2 pt-2">
            <button (click)="pendingSelection.set(null)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button
              (click)="confirmPageSelection()"
              [disabled]="selecting() || selectedPageIds().length === 0"
              class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold disabled:opacity-50 cursor-pointer transition">
              {{ selecting() ? 'Connecting...' : 'Connect Selected (' + selectedPageIds().length + ')' }}
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class SettingsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly auth = inject(AuthService);
  readonly tour = inject(GuidedTourService);

  channels = signal<ConnectedChannel[]>([]);
  error = signal<string | null>(null);
  oauthSuccess = signal<string | null>(null);
  oauthError = signal<string | null>(null);
  pendingSelection = signal<MetaPendingSelection | null>(null);
  selectedPageIds = signal<string[]>([]);
  selectionError = signal<string | null>(null);
  selecting = signal(false);
  pageForm = { externalPageId: '', pageName: '', accessToken: '' };

  ngOnInit(): void {
    this.route.queryParams.subscribe((params) => {
      if (params['meta_select']) {
        const key = params['meta_select'];
        this.router.navigate([], { replaceUrl: true, queryParams: {} });
        this.api.getPendingMetaSelection(key).subscribe({
          next: (res) => {
            this.pendingSelection.set(res);
            this.selectedPageIds.set([]);
            this.selectionError.set(null);
          },
          error: (e) => this.oauthError.set(e?.error?.message ?? 'OAuth page selection session expired. Please try again.')
        });
      } else if (params['meta_connected'] !== undefined) {
        this.oauthSuccess.set(`Successfully connected ${params['meta_connected']} Facebook Page(s) via Meta OAuth!`);
        this.router.navigate([], { replaceUrl: true, queryParams: {} });
      } else if (params['meta_error']) {
        this.oauthError.set(params['meta_error']);
        this.router.navigate([], { replaceUrl: true, queryParams: {} });
      }
    });
    this.loadChannels();
    this.tour.autoStartPageTour('settings');
  }

  toggleSelectedPage(pageId: string) {
    const cur = this.selectedPageIds();
    this.selectedPageIds.set(cur.includes(pageId) ? cur.filter((id) => id !== pageId) : [...cur, pageId]);
  }

  confirmPageSelection() {
    const sel = this.pendingSelection();
    if (!sel || this.selectedPageIds().length === 0) return;
    this.selecting.set(true);
    this.selectionError.set(null);
    this.api.completeMetaSelection(sel.selectionKey, this.selectedPageIds()).subscribe({
      next: (connected) => {
        this.selecting.set(false);
        this.pendingSelection.set(null);
        this.oauthSuccess.set(`Successfully connected ${connected.length} Facebook Page(s)!`);
        this.loadChannels();
      },
      error: (e) => {
        this.selecting.set(false);
        this.selectionError.set(e?.error?.message ?? 'Could not connect selected page(s).');
      }
    });
  }

  loadChannels() {
    this.api.getChannels().subscribe((list) => this.channels.set(list));
  }

  startMetaOAuth() {
    this.api.getMetaConnectUrl().subscribe((res) => {
      window.location.href = res.authorizationUrl;
    });
  }

  connectManual() {
    this.error.set(null);
    if (!this.pageForm.externalPageId.trim() || !this.pageForm.pageName.trim() || !this.pageForm.accessToken.trim()) return;
    this.api.connectMetaPage({
      externalPageId: this.pageForm.externalPageId,
      pageName: this.pageForm.pageName,
      accessToken: this.pageForm.accessToken,
      subscribeWebhook: true
    }).subscribe({
      next: () => {
        this.pageForm = { externalPageId: '', pageName: '', accessToken: '' };
        this.loadChannels();
      },
      error: (err) => this.error.set(err?.error?.message ?? 'Failed to connect page.')
    });
  }

  disconnect(id: string) {
    this.api.disconnectChannel(id).subscribe(() => this.loadChannels());
  }
}
