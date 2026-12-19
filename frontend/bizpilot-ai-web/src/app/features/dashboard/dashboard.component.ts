import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { AnalyticsOverview } from '../../core/models/api.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [DecimalPipe, DatePipe, RouterLink],
  template: `
    <div class="p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 class="text-2xl font-bold text-slate-900">
            {{ auth.activeWorkspace()?.name }} — Overview
          </h1>
          <p class="text-sm text-slate-500 mt-0.5">
            Real-time Messenger automation, live BDT sales & Azure gpt-5-mini usage
          </p>
        </div>
        <div class="flex gap-2.5">
          <a routerLink="/inbox" class="px-4 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold shadow-sm transition-colors">
            Open Unified Inbox
          </a>
          <a routerLink="/marketing-studio" class="px-4 py-2 rounded-lg bg-white hover:bg-slate-50 border border-slate-200 text-slate-700 text-sm font-semibold transition-colors">
            AI Marketing Studio
          </a>
        </div>
      </div>

      @if (loading()) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          @for (i of [1,2,3,4]; track i) {
            <div class="h-28 rounded-xl bg-white border border-slate-200 animate-pulse"></div>
          }
        </div>
      } @else if (data(); as d) {
        <!-- KPI Cards -->
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div class="bg-white rounded-xl border border-slate-200 p-5 shadow-xs">
            <div class="text-xs font-semibold uppercase tracking-wide text-slate-500">Total Conversations</div>
            <div class="mt-2 flex items-baseline justify-between">
              <span class="text-3xl font-bold text-slate-900">{{ d.totalConversations }}</span>
              <span class="text-xs font-medium px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700">
                {{ d.aiHandledConversations }} AI Active
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">{{ d.openConversations }} open · {{ d.humanHandledConversations }} human handling</div>
          </div>

          <div class="bg-white rounded-xl border border-slate-200 p-5 shadow-xs">
            <div class="text-xs font-semibold uppercase tracking-wide text-slate-500">Total Order Value</div>
            <div class="mt-2 flex items-baseline justify-between">
              <span class="text-3xl font-bold text-emerald-700">৳{{ d.totalOrderValueBdt | number:'1.0-0' }}</span>
              <span class="text-xs font-medium px-2 py-0.5 rounded-full bg-slate-100 text-slate-700">
                {{ d.ordersCreated }} Orders
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">{{ d.leadsGenerated }} sales leads captured</div>
          </div>

          <div class="bg-white rounded-xl border border-slate-200 p-5 shadow-xs">
            <div class="text-xs font-semibold uppercase tracking-wide text-slate-500">Catalog & Stock</div>
            <div class="mt-2 flex items-baseline justify-between">
              <span class="text-3xl font-bold text-slate-900">{{ d.totalProducts }}</span>
              <span class="text-xs font-medium px-2 py-0.5 rounded-full"
                [class]="d.lowStockVariants > 0 ? 'bg-amber-50 text-amber-700' : 'bg-emerald-50 text-emerald-700'">
                {{ d.lowStockVariants }} Low Stock
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">Live inventory synced with AI Agent</div>
          </div>

          <div class="bg-white rounded-xl border border-slate-200 p-5 shadow-xs">
            <div class="text-xs font-semibold uppercase tracking-wide text-slate-500">Azure gpt-5-mini Usage</div>
            <div class="mt-2 flex items-baseline justify-between">
              <span class="text-3xl font-bold text-slate-900">{{ d.totalAiRequests }}</span>
              <span class="text-xs font-mono text-slate-500">{{ d.totalAiTokensUsed | number }} tok</span>
            </div>
            <div class="mt-2 text-xs text-slate-500">
              {{ d.publishedPosts }} published · {{ d.marketingDrafts }} drafts
            </div>
          </div>
        </div>

        <!-- Subscription Plan Usage & Quick Modules -->
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div class="lg:col-span-2 bg-white rounded-xl border border-slate-200 p-6 shadow-xs">
            <div class="flex items-center justify-between mb-5">
              <div>
                <h2 class="font-bold text-slate-900">Plan Allowance — {{ d.subscription.planName }} Plan</h2>
                <p class="text-xs text-slate-500">
                  ৳{{ d.subscription.monthlyPriceBdt | number:'1.0-0' }} / month
                  @if (d.subscription.endDate) {
                    · Expires {{ d.subscription.endDate | date:'mediumDate' }}
                  }
                  · Human inbox always stays online
                </p>
              </div>
              <span class="px-2.5 py-1 rounded-full text-xs font-semibold"
                [class]="d.subscription.status === 'Active' ? 'bg-emerald-100 text-emerald-800' : (d.subscription.status === 'Trial' ? 'bg-amber-100 text-amber-800' : 'bg-rose-100 text-rose-800')">
                {{ d.subscription.status || 'Active' }}
              </span>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-5">
              <div>
                <div class="flex justify-between text-xs font-medium mb-1">
                  <span class="text-slate-600">Connected Facebook Pages</span>
                  <span class="text-slate-900">{{ d.subscription.connectedChannelsUsed }} / {{ d.subscription.maxChannels }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-emerald-500 rounded-full" [style.width.%]="pct(d.subscription.connectedChannelsUsed, d.subscription.maxChannels)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1">
                  <span class="text-slate-600">Monthly AI Credits</span>
                  <span class="text-slate-900">{{ d.subscription.aiCreditsUsed }} / {{ d.subscription.maxAiCredits }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-teal-500 rounded-full" [style.width.%]="pct(d.subscription.aiCreditsUsed, d.subscription.maxAiCredits)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1">
                  <span class="text-slate-600">Catalog Products</span>
                  <span class="text-slate-900">{{ d.subscription.productsUsed }} / {{ d.subscription.maxProducts }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-indigo-500 rounded-full" [style.width.%]="pct(d.subscription.productsUsed, d.subscription.maxProducts)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1">
                  <span class="text-slate-600">Team Members</span>
                  <span class="text-slate-900">{{ d.subscription.teamMembersUsed }} / {{ d.subscription.maxTeamMembers }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-amber-500 rounded-full" [style.width.%]="pct(d.subscription.teamMembersUsed, d.subscription.maxTeamMembers)"></div>
                </div>
              </div>
            </div>
          </div>

          <div class="bg-slate-900 text-white rounded-xl p-6 flex flex-col justify-between">
            <div>
              <span class="text-xs font-semibold uppercase tracking-wider text-emerald-400">F-Commerce Flow</span>
              <h3 class="text-lg font-bold mt-1">Test End-to-End AI Sales</h3>
              <p class="text-sm text-slate-300 mt-2">
                Simulate an incoming Bangla Messenger query like <em>"Apnader black color-er shirt ache?"</em> and watch Azure <code class="text-emerald-300">gpt-5-mini</code> check live stock and reply automatically.
              </p>
            </div>
            <div class="mt-5 flex flex-col gap-2">
              <a routerLink="/inbox" class="text-center py-2 px-4 rounded-lg bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-semibold text-sm transition-colors">
                Launch Inbox & Simulator →
              </a>
              <a routerLink="/ai-agents" class="text-center py-2 px-4 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-200 font-medium text-sm transition-colors">
                Configure AI Agent & FAQ KB
              </a>
            </div>
          </div>
        </div>
      }
    </div>
  `
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly auth = inject(AuthService);

  loading = signal(true);
  data = signal<AnalyticsOverview | null>(null);

  ngOnInit(): void {
    this.api.getAnalyticsOverview().subscribe({
      next: (res) => {
        this.data.set(res);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  pct(used: number, max: number): number {
    if (max <= 0) return 0;
    return Math.min(100, Math.round((used / max) * 100));
  }
}
