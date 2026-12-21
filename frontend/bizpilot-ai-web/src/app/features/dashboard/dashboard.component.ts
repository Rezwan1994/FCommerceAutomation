import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import { AnalyticsOverview } from '../../core/models/api.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [DecimalPipe, DatePipe, RouterLink],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 w-full space-y-6">
      <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">
            {{ auth.activeWorkspace()?.name }} — Overview
          </h1>
          <p class="text-sm text-slate-500 mt-0.5">
            Real-time Messenger automation, live BDT sales & Azure gpt-5-mini usage
          </p>
        </div>
        <div class="flex flex-wrap gap-2.5">
          <button
            type="button"
            (click)="tour.startTour('dashboard')"
            class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-amber-50 via-sky-50 to-cyan-50 hover:from-amber-100/80 hover:to-cyan-100/80 border border-cyan-200/80 text-slate-800 text-sm font-semibold shadow-2xs transition cursor-pointer">
            <span>✨</span>
            <span>Guide Tour</span>
          </button>
          <a routerLink="/inbox" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs transition-all">
            Open Unified Inbox
          </a>
          <a routerLink="/marketing-studio" class="px-4 py-2 rounded-xl bg-white hover:bg-slate-50 border border-slate-200 text-slate-700 text-sm font-semibold shadow-2xs transition-colors">
            AI Marketing Studio
          </a>
        </div>
      </div>

      @if (loading()) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          @for (i of [1,2,3,4]; track i) {
            <div class="h-28 rounded-2xl bg-white border border-slate-200/80 animate-pulse"></div>
          }
        </div>
      } @else if (data(); as d) {
        <!-- KPI Cards -->
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4" data-tour="dashboard-kpis">
          <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-xs hover:shadow-md transition-shadow">
            <div class="text-xs font-semibold uppercase tracking-wider text-slate-500">Total Conversations</div>
            <div class="mt-2.5 flex items-baseline justify-between gap-2">
              <span class="text-3xl font-bold text-slate-900">{{ d.totalConversations }}</span>
              <span class="text-xs font-semibold px-2.5 py-0.5 rounded-full bg-blue-50 text-blue-700 border border-blue-100">
                {{ d.aiHandledConversations }} AI Active
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">{{ d.openConversations }} open · {{ d.humanHandledConversations }} human handling</div>
          </div>

          <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-xs hover:shadow-md transition-shadow">
            <div class="text-xs font-semibold uppercase tracking-wider text-slate-500">Total Order Value</div>
            <div class="mt-2.5 flex items-baseline justify-between gap-2">
              <span class="text-3xl font-bold text-blue-700">৳{{ d.totalOrderValueBdt | number:'1.0-0' }}</span>
              <span class="text-xs font-semibold px-2.5 py-0.5 rounded-full bg-slate-100 text-slate-700">
                {{ d.ordersCreated }} Orders
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">{{ d.leadsGenerated }} sales leads captured</div>
          </div>

          <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-xs hover:shadow-md transition-shadow">
            <div class="text-xs font-semibold uppercase tracking-wider text-slate-500">Catalog & Stock</div>
            <div class="mt-2.5 flex items-baseline justify-between gap-2">
              <span class="text-3xl font-bold text-slate-900">{{ d.totalProducts }}</span>
              <span class="text-xs font-semibold px-2.5 py-0.5 rounded-full"
                [class]="d.lowStockVariants > 0 ? 'bg-amber-50 text-amber-700 border border-amber-200' : 'bg-cyan-50 text-cyan-700 border border-cyan-100'">
                {{ d.lowStockVariants }} Low Stock
              </span>
            </div>
            <div class="mt-2 text-xs text-slate-500">Live inventory synced with AI Agent</div>
          </div>

          <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-xs hover:shadow-md transition-shadow">
            <div class="text-xs font-semibold uppercase tracking-wider text-slate-500">Azure gpt-5-mini Usage</div>
            <div class="mt-2.5 flex items-baseline justify-between gap-2">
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
          <div class="lg:col-span-2 bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 shadow-xs" data-tour="dashboard-plan">
            <div class="flex flex-wrap items-center justify-between gap-3 mb-5">
              <div>
                <h2 class="font-bold text-slate-900">Plan Allowance — {{ d.subscription.planName }} Plan</h2>
                <p class="text-xs text-slate-500 mt-0.5">
                  ৳{{ d.subscription.monthlyPriceBdt | number:'1.0-0' }} / month
                  @if (d.subscription.endDate) {
                    · Expires {{ d.subscription.endDate | date:'mediumDate' }}
                  }
                  · Human inbox always stays online
                </p>
              </div>
              <span class="px-3 py-1 rounded-full text-xs font-semibold"
                [class]="d.subscription.status === 'Active' ? 'bg-blue-50 text-blue-700 border border-blue-200' : (d.subscription.status === 'Trial' ? 'bg-amber-50 text-amber-800 border border-amber-200' : 'bg-rose-50 text-rose-700 border border-rose-200')">
                {{ d.subscription.status || 'Active' }}
              </span>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-5">
              <div>
                <div class="flex justify-between text-xs font-medium mb-1.5">
                  <span class="text-slate-600">Connected Facebook Pages</span>
                  <span class="text-slate-900 font-semibold">{{ d.subscription.connectedChannelsUsed }} / {{ d.subscription.maxChannels }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-gradient-to-r from-blue-600 to-cyan-500 rounded-full" [style.width.%]="pct(d.subscription.connectedChannelsUsed, d.subscription.maxChannels)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1.5">
                  <span class="text-slate-600">Monthly AI Credits</span>
                  <span class="text-slate-900 font-semibold">{{ d.subscription.aiCreditsUsed }} / {{ d.subscription.maxAiCredits }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-cyan-500 rounded-full" [style.width.%]="pct(d.subscription.aiCreditsUsed, d.subscription.maxAiCredits)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1.5">
                  <span class="text-slate-600">Catalog Products</span>
                  <span class="text-slate-900 font-semibold">{{ d.subscription.productsUsed }} / {{ d.subscription.maxProducts }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-indigo-500 rounded-full" [style.width.%]="pct(d.subscription.productsUsed, d.subscription.maxProducts)"></div>
                </div>
              </div>

              <div>
                <div class="flex justify-between text-xs font-medium mb-1.5">
                  <span class="text-slate-600">Team Members</span>
                  <span class="text-slate-900 font-semibold">{{ d.subscription.teamMembersUsed }} / {{ d.subscription.maxTeamMembers }}</span>
                </div>
                <div class="h-2 bg-slate-100 rounded-full overflow-hidden">
                  <div class="h-full bg-sky-500 rounded-full" [style.width.%]="pct(d.subscription.teamMembersUsed, d.subscription.maxTeamMembers)"></div>
                </div>
              </div>
            </div>
          </div>

          <div class="bg-gradient-to-br from-[#0B1938] via-[#102657] to-[#163B80] text-white rounded-2xl p-6 flex flex-col justify-between shadow-md" data-tour="dashboard-simulator-cta">
            <div>
              <span class="text-xs font-semibold uppercase tracking-wider text-cyan-300">F-Commerce Flow</span>
              <h3 class="text-lg font-bold mt-1">Test End-to-End AI Sales</h3>
              <p class="text-sm text-slate-200/90 mt-2 leading-relaxed">
                Simulate an incoming Bangla Messenger query like <em>"Apnader black color-er shirt ache?"</em> and watch Azure <code class="text-cyan-300">gpt-5-mini</code> check live stock and reply automatically.
              </p>
            </div>
            <div class="mt-5 flex flex-col gap-2">
              <a routerLink="/inbox" class="text-center py-2.5 px-4 rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 hover:from-cyan-300 hover:to-blue-400 text-slate-950 font-semibold text-sm transition-all">
                Launch Inbox & Simulator →
              </a>
              <a routerLink="/ai-agents" class="text-center py-2.5 px-4 rounded-xl bg-white/10 hover:bg-white/15 text-white font-medium text-sm transition-colors">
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
  readonly tour = inject(GuidedTourService);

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
