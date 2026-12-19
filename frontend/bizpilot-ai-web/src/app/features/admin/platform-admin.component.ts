import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { AdminTenantSummaryDto, SubscriptionPlanDto } from '../../core/models/api.models';

@Component({
  selector: 'app-platform-admin',
  standalone: true,
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900">Platform Super Admin — Pricing & Restrictions</h1>
          <p class="text-xs sm:text-sm text-slate-500">Control live landing page pricing plans, feature flags, quotas, and tenant subscriptions</p>
        </div>

        <div class="flex rounded-xl bg-slate-200/70 p-1 text-xs sm:text-sm font-semibold">
          <button (click)="tab.set('plans')" class="px-4 py-1.5 rounded-lg cursor-pointer transition-colors"
            [class]="tab() === 'plans' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-600'">
            Pricing Plans
          </button>
          <button (click)="tab.set('tenants')" class="px-4 py-1.5 rounded-lg cursor-pointer transition-colors"
            [class]="tab() === 'tenants' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-600'">
            Tenants & Restrictions
          </button>
        </div>
      </div>

      @if (error()) {
        <div class="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-sm">{{ error() }}</div>
      }
      @if (success()) {
        <div class="p-3 rounded-xl bg-blue-50 border border-blue-200 text-blue-800 text-sm">{{ success() }}</div>
      }

      @if (tab() === 'plans') {
        <div class="flex justify-end">
          <button (click)="openNewPlan()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer transition">
            + Create Plan
          </button>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
          @for (p of plans(); track p.id) {
            <div class="bg-white rounded-2xl border p-5 shadow-xs flex flex-col justify-between space-y-4"
              [class]="p.isPopular ? 'border-blue-500 ring-1 ring-blue-500' : 'border-slate-200/80'">
              <div>
                <div class="flex items-center justify-between gap-2">
                  <h3 class="font-bold text-slate-900 text-lg">{{ p.name }}</h3>
                  <span class="shrink-0 text-[11px] font-semibold px-2 py-0.5 rounded-full"
                    [class]="p.isActive ? 'bg-blue-100 text-blue-800' : 'bg-slate-100 text-slate-500'">
                    {{ p.isActive ? 'Live on Landing' : 'Hidden' }}
                  </span>
                </div>
                <p class="text-xs text-slate-500 mt-0.5">{{ p.tagline }}</p>
                <div class="mt-3 text-3xl font-extrabold text-slate-900">৳{{ p.monthlyPriceBdt | number:'1.0-0' }}<span class="text-xs font-normal text-slate-500"> / mo</span></div>

                <div class="mt-4 space-y-1 text-xs text-slate-600 border-t border-slate-100 pt-3">
                  <div>Pages: <strong>{{ p.maxChannels }}</strong> · Team: <strong>{{ p.maxTeamMembers }}</strong></div>
                  <div>Products: <strong>{{ p.maxProducts | number }}</strong> · AI Credits: <strong>{{ p.maxAiCredits | number }}</strong></div>
                  <div>Marketing Studio: <strong>{{ p.allowMarketingStudio ? 'Yes' : 'Locked' }}</strong></div>
                  <div>Scheduling: <strong>{{ p.allowContentScheduling ? 'Yes' : 'Locked' }}</strong></div>
                </div>
              </div>

              <button (click)="editPlan(p)" class="w-full py-2 rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-xs font-semibold cursor-pointer transition">
                Edit Plan & Limits
              </button>
            </div>
          }
        </div>
      } @else {
        <div class="bg-white rounded-2xl border border-slate-200/80 overflow-x-auto shadow-xs">
          <table class="w-full min-w-[720px] text-sm text-left">
            <thead class="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
              <tr>
                <th class="px-5 py-3.5">Workspace</th>
                <th class="px-5 py-3.5">Owner</th>
                <th class="px-5 py-3.5">Current Plan</th>
                <th class="px-5 py-3.5">Status & Expiry</th>
                <th class="px-5 py-3.5">Usage (Ch / Prod / AI)</th>
                <th class="px-5 py-3.5 text-right">Action</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-200">
              @for (t of tenants(); track t.tenantId) {
                <tr class="hover:bg-slate-50/70 transition">
                  <td class="px-5 py-3.5">
                    <div class="font-bold text-slate-900">{{ t.name }}</div>
                    <div class="text-xs text-slate-400 font-mono">{{ t.slug }}</div>
                  </td>
                  <td class="px-5 py-3.5 text-xs text-slate-700">{{ t.ownerEmail }}</td>
                  <td class="px-5 py-3.5 font-semibold text-blue-700">{{ t.planName }}</td>
                  <td class="px-5 py-3.5 text-xs">
                    <span class="px-2 py-0.5 rounded-full font-semibold"
                      [class]="t.subscriptionStatus === 'Active' ? 'bg-blue-100 text-blue-800' : (t.subscriptionStatus === 'Trial' ? 'bg-amber-100 text-amber-800' : 'bg-rose-100 text-rose-800')">
                      {{ t.subscriptionStatus }}
                    </span>
                    @if (!t.isActive) {
                      <span class="ml-1 px-2 py-0.5 rounded-full bg-rose-600 text-white font-semibold">Tenant Disabled</span>
                    }
                    <div class="text-slate-400 mt-1">
                      {{ t.subscriptionEndDate ? ('Ends ' + (t.subscriptionEndDate | date:'mediumDate')) : 'No expiry' }}
                    </div>
                  </td>
                  <td class="px-5 py-3.5 text-xs font-mono text-slate-700">
                    {{ t.connectedChannelsCount }} / {{ t.productsCount }} / {{ t.aiCreditsUsedThisMonth }}
                  </td>
                  <td class="px-5 py-3.5 text-right">
                    <button (click)="openTenantEdit(t)" class="px-3 py-1.5 rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-xs font-semibold cursor-pointer transition">
                      Manage
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </div>

    <!-- Edit/Create Plan Modal -->
    @if (showPlanModal()) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-xs flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl space-y-4 max-h-[92vh] overflow-y-auto">
          <h2 class="font-bold text-slate-900 text-lg">{{ editingPlanId() ? 'Edit Pricing Plan' : 'Create Pricing Plan' }}</h2>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
            <div>
              <label class="text-xs font-semibold text-slate-700">Plan Name</label>
              <input [(ngModel)]="planForm.name" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Monthly Price (BDT ৳)</label>
              <input [(ngModel)]="planForm.monthlyPriceBdt" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div class="sm:col-span-2">
              <label class="text-xs font-semibold text-slate-700">Tagline (shown on landing page)</label>
              <input [(ngModel)]="planForm.tagline" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Max Facebook Pages</label>
              <input [(ngModel)]="planForm.maxChannels" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Max Team Members</label>
              <input [(ngModel)]="planForm.maxTeamMembers" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Max Products</label>
              <input [(ngModel)]="planForm.maxProducts" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Max Monthly AI Credits</label>
              <input [(ngModel)]="planForm.maxAiCredits" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Display Order</label>
              <input [(ngModel)]="planForm.displayOrder" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div class="flex flex-col justify-end gap-1.5 text-xs">
              <label class="inline-flex items-center gap-2"><input type="checkbox" [(ngModel)]="planForm.allowMarketingStudio" class="accent-blue-600" /> Allow AI Marketing Studio</label>
              <label class="inline-flex items-center gap-2"><input type="checkbox" [(ngModel)]="planForm.allowContentScheduling" class="accent-blue-600" /> Allow Post Scheduling</label>
              <label class="inline-flex items-center gap-2"><input type="checkbox" [(ngModel)]="planForm.isPopular" class="accent-blue-600" /> Highlight as Popular</label>
              <label class="inline-flex items-center gap-2"><input type="checkbox" [(ngModel)]="planForm.isActive" class="accent-blue-600" /> Active (Show on Landing)</label>
            </div>
            <div class="sm:col-span-2">
              <label class="text-xs font-semibold text-slate-700">Feature Bullets (one per line)</label>
              <textarea [(ngModel)]="planFeaturesText" rows="4" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-xs focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500"></textarea>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <button (click)="showPlanModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button (click)="savePlan()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold cursor-pointer transition">Save Plan</button>
          </div>
        </div>
      </div>
    }

    <!-- Edit Tenant Subscription Modal -->
    @if (editingTenant(); as t) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-xs flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
          <h2 class="font-bold text-slate-900">Manage Tenant — {{ t.name }}</h2>
          <div class="space-y-3 text-sm">
            <div>
              <label class="text-xs font-semibold text-slate-700">Subscription Plan</label>
              <select [(ngModel)]="tenantForm.subscriptionPlanId" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
                @for (p of plans(); track p.id) {
                  <option [value]="p.id">{{ p.name }} (৳{{ p.monthlyPriceBdt }})</option>
                }
              </select>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Subscription Status</label>
              <select [(ngModel)]="tenantForm.status" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
                <option value="Active">Active</option>
                <option value="Trial">Trial</option>
                <option value="PastDue">PastDue</option>
                <option value="Suspended">Suspended (Blocks writes & AI)</option>
                <option value="Cancelled">Cancelled</option>
              </select>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Extend Validity (Days, 0 = unchanged)</label>
              <input [(ngModel)]="tenantForm.extendDays" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <label class="inline-flex items-center gap-2 text-xs font-semibold text-slate-700">
              <input type="checkbox" [(ngModel)]="tenantForm.isTenantActive" class="accent-blue-600" /> Workspace Active (allow login)
            </label>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <button (click)="editingTenant.set(null)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button (click)="saveTenant()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold cursor-pointer transition">Update Subscription</button>
          </div>
        </div>
      </div>
    }
  `
})
export class PlatformAdminComponent implements OnInit {
  private readonly api = inject(ApiService);

  tab = signal<'plans' | 'tenants'>('plans');
  plans = signal<SubscriptionPlanDto[]>([]);
  tenants = signal<AdminTenantSummaryDto[]>([]);
  error = signal<string | null>(null);
  success = signal<string | null>(null);

  showPlanModal = signal(false);
  editingPlanId = signal<string | null>(null);
  planFeaturesText = '';
  planForm = {
    name: '',
    tagline: '',
    monthlyPriceBdt: 499,
    maxChannels: 1,
    maxTeamMembers: 1,
    maxAiCredits: 500,
    maxProducts: 100,
    allowMarketingStudio: true,
    allowContentScheduling: true,
    isPopular: false,
    displayOrder: 1,
    isActive: true
  };

  editingTenant = signal<AdminTenantSummaryDto | null>(null);
  tenantForm = {
    subscriptionPlanId: '',
    status: 'Active',
    extendDays: 30,
    isTenantActive: true
  };

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll() {
    this.api.getAdminPlans().subscribe({
      next: (p) => this.plans.set(p),
      error: (e) => this.error.set(e?.error?.message ?? 'Super Admin access required.')
    });
    this.api.getAdminTenants().subscribe({
      next: (t) => this.tenants.set(t),
      error: () => {}
    });
  }

  openNewPlan() {
    this.editingPlanId.set(null);
    this.planForm = {
      name: '', tagline: '', monthlyPriceBdt: 999, maxChannels: 2, maxTeamMembers: 3,
      maxAiCredits: 1500, maxProducts: 500, allowMarketingStudio: true, allowContentScheduling: true,
      isPopular: false, displayOrder: this.plans().length + 1, isActive: true
    };
    this.planFeaturesText = '2 Facebook Pages\n3 team members\nUp to 500 products';
    this.showPlanModal.set(true);
  }

  editPlan(p: SubscriptionPlanDto) {
    this.editingPlanId.set(p.id);
    this.planForm = {
      name: p.name, tagline: p.tagline, monthlyPriceBdt: p.monthlyPriceBdt,
      maxChannels: p.maxChannels, maxTeamMembers: p.maxTeamMembers,
      maxAiCredits: p.maxAiCredits, maxProducts: p.maxProducts,
      allowMarketingStudio: p.allowMarketingStudio, allowContentScheduling: p.allowContentScheduling,
      isPopular: p.isPopular, displayOrder: p.displayOrder, isActive: p.isActive
    };
    this.planFeaturesText = (p.features ?? []).join('\n');
    this.showPlanModal.set(true);
  }

  savePlan() {
    this.error.set(null);
    this.success.set(null);
    const payload = {
      ...this.planForm,
      features: this.planFeaturesText.split('\n').map((s) => s.trim()).filter(Boolean)
    };
    const id = this.editingPlanId();
    const obs = id ? this.api.updatePlan(id, payload) : this.api.createPlan(payload);
    obs.subscribe({
      next: () => {
        this.showPlanModal.set(false);
        this.success.set('Pricing plan saved! Landing page & plan quotas are now updated.');
        this.loadAll();
      },
      error: (e) => this.error.set(e?.error?.message ?? 'Failed to save plan.')
    });
  }

  openTenantEdit(t: AdminTenantSummaryDto) {
    this.editingTenant.set(t);
    this.tenantForm = {
      subscriptionPlanId: t.subscriptionPlanId ?? (this.plans()[0]?.id ?? ''),
      status: t.subscriptionStatus === 'None' ? 'Active' : t.subscriptionStatus,
      extendDays: 30,
      isTenantActive: t.isActive
    };
  }

  saveTenant() {
    const t = this.editingTenant();
    if (!t) return;
    this.api.updateTenantSubscription(t.tenantId, {
      subscriptionPlanId: this.tenantForm.subscriptionPlanId,
      status: this.tenantForm.status,
      extendDays: this.tenantForm.extendDays > 0 ? this.tenantForm.extendDays : null,
      isTenantActive: this.tenantForm.isTenantActive
    }).subscribe({
      next: () => {
        this.editingTenant.set(null);
        this.success.set(`Updated subscription for ${t.name}.`);
        this.loadAll();
      },
      error: (e) => this.error.set(e?.error?.message ?? 'Failed to update tenant subscription.')
    });
  }
}
