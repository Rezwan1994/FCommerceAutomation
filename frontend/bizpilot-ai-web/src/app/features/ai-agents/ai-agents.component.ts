import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import { AiAgent, AiTestResponse, KnowledgeSource } from '../../core/models/api.models';

type TrainingTab = 'persona' | 'faq' | 'order-payment' | 'tools' | 'tags';

interface AiTagRule {
  id: string;
  name: string;
  color: 'teal' | 'blue' | 'rose' | 'amber' | 'purple';
  description: string;
  prompt: string;
  enabled: boolean;
}

interface OrderPolicyConfig {
  collectOrders: boolean;
  paymentMode: string;
  hubCity: string;
  insideDhakaFee: number;
  outsideDhakaFee: number;
  freeDeliveryLeverage: boolean;
  mfsProvider: string;
  mfsType: string;
  mfsNumber: string;
  paymentNote: string;
}

const DEFAULT_TAGS: AiTagRule[] = [
  {
    id: 'tag-order-status',
    name: 'Order Status',
    color: 'teal',
    description: 'Track existing orders',
    prompt: 'If the customer asks about an order status, politely ask for the order number (e.g. ORD-...) if unavailable, then call get_order_status and explain clearly.',
    enabled: true
  },
  {
    id: 'tag-pricing',
    name: 'Pricing Inquiry',
    color: 'blue',
    description: 'Product price & discount queries',
    prompt: 'If the customer asks about pricing, discounts, or packages, check live catalog prices using search_products and share accurate BDT (৳) prices.',
    enabled: true
  },
  {
    id: 'tag-human',
    name: 'Human Support',
    color: 'rose',
    description: 'Escalation to human agent',
    prompt: 'If the customer wants to talk to a human, requests an agent, has a complaint/refund request, or is frustrated, call assign_human_agent and politely confirm.',
    enabled: true
  },
  {
    id: 'tag-hours',
    name: 'Business Hours',
    color: 'amber',
    description: 'Store & delivery timing',
    prompt: 'If the customer asks about shop timing or delivery duration, reply clearly with store hours (10 AM – 10 PM) and Inside Dhaka 24-48h / Outside Dhaka 2-4 days.',
    enabled: true
  }
];

const TAG_STORAGE_KEY = 'qareebai_ai_tag_rules_v1';
const POLICY_STORAGE_KEY = 'qareebai_ai_order_policy_v1';

@Component({
  selector: 'app-ai-agents',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 w-full space-y-6">
      <!-- Page Header -->
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div class="text-[11px] font-bold uppercase tracking-wider text-blue-600">Automation › AI Training Hub</div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">AI Customer Agent & Training Studio</h1>
          <p class="text-xs sm:text-sm text-slate-500">Powered by Azure OpenAI <code class="text-blue-700 font-semibold">gpt-5-mini</code> with Vision, Live Catalog & Messenger Receipt Cards</p>
        </div>
        <div class="flex items-center gap-2">
          @if (savedBanner()) {
            <span class="text-xs font-semibold text-blue-700 bg-blue-50 border border-blue-200 px-3 py-1.5 rounded-xl">✓ Saved & Synced</span>
          }
          <button
            type="button"
            (click)="tour.startTour('ai-agents')"
            class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-amber-50 via-sky-50 to-cyan-50 hover:from-amber-100/80 hover:to-cyan-100/80 border border-cyan-200/80 text-slate-800 text-xs sm:text-sm font-semibold shadow-2xs transition cursor-pointer">
            <span>✨</span>
            <span>Guide Tour</span>
          </button>
        </div>
      </div>

      <!-- AI Readiness + Horizontal Pill Tabs Bar -->
      <div class="bg-white rounded-2xl border border-slate-200/80 p-4 shadow-xs flex flex-col xl:flex-row xl:items-center justify-between gap-4">
        <div class="flex items-center gap-3 min-w-[210px]">
          <div class="flex-1">
            <div class="flex items-center justify-between text-xs font-bold mb-1.5">
              <span class="text-slate-700">AI Readiness</span>
              <span class="text-blue-700">{{ readinessPercent() }}%</span>
            </div>
            <div class="h-2 rounded-full bg-slate-100 overflow-hidden">
              <div class="h-full rounded-full bg-gradient-to-r from-blue-600 to-cyan-500 transition-all duration-300"
                [style.width.%]="readinessPercent()"></div>
            </div>
          </div>
        </div>

        <div class="flex flex-wrap gap-2">
          @for (t of tabs; track t.id) {
            <button type="button" (click)="activeTab.set(t.id)"
              class="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl text-xs font-semibold border transition cursor-pointer"
              [class]="activeTab() === t.id
                ? 'bg-[#0B1938] text-white border-[#0B1938] shadow-xs'
                : 'bg-slate-50 text-slate-700 border-slate-200 hover:border-blue-300 hover:bg-blue-50/40'">
              <span>{{ t.icon }}</span>
              <span>{{ t.label }}</span>
              @if (isTabComplete(t.id)) {
                <span class="text-[10px] px-1.5 py-0.2 rounded-full"
                  [class]="activeTab() === t.id ? 'bg-cyan-400 text-[#0B1938] font-bold' : 'bg-blue-100 text-blue-700 font-bold'">✓</span>
              }
            </button>
          }
        </div>
      </div>

      <!-- Main Grid: Active Training Tab (2 cols) + Live Test Sandbox (1 col) -->
      <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 items-start">
        <div class="lg:col-span-2 space-y-6">
          <!-- TAB 1: Persona & Prompt -->
          @if (activeTab() === 'persona') {
            <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-5 shadow-xs" data-tour="ai-agent-config">
              <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <div class="flex items-center gap-2">
                    <h2 class="font-bold text-slate-900 text-base sm:text-lg">Persona & Core Instructions</h2>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full"
                      [class]="agent()?.isEnabled ? 'bg-blue-100 text-blue-800' : 'bg-slate-100 text-slate-500'">
                      {{ agent()?.isEnabled ? 'Active' : 'Paused' }}
                    </span>
                  </div>
                  <p class="text-xs text-slate-500 mt-0.5">Define your AI assistant's identity, language, brand tone, and human handoff behavior.</p>
                </div>
                <button type="button" (click)="loadDefaultPersona()"
                  class="px-3 py-1.5 rounded-xl border border-slate-200 hover:bg-slate-50 text-xs font-semibold text-slate-700 cursor-pointer transition">
                  Load Default Persona
                </button>
              </div>

              @if (agent(); as a) {
                <!-- Master Toggle Card -->
                <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <div class="font-semibold text-sm text-slate-900">AI Auto-Reply Master Switch</div>
                    <div class="text-xs text-slate-500">Automatically answer incoming Facebook Messenger queries 24/7</div>
                  </div>
                  <label class="inline-flex items-center gap-2 cursor-pointer font-semibold text-xs text-blue-700">
                    <input type="checkbox" [(ngModel)]="a.isEnabled" class="h-4 w-4 accent-blue-600" />
                    <span>{{ a.isEnabled ? 'AI Online' : 'AI Off' }}</span>
                  </label>
                </div>

                <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                  <div>
                    <label class="text-xs font-semibold text-slate-700">Assistant Public Name *</label>
                    <input [(ngModel)]="a.name" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none" />
                  </div>
                  <div>
                    <label class="text-xs font-semibold text-slate-700">Language</label>
                    <select [(ngModel)]="a.language" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none">
                      <option value="Both">Bangla & English (Both)</option>
                      <option value="Bangla">Bangla Only</option>
                      <option value="English">English Only</option>
                    </select>
                  </div>
                  <div>
                    <label class="text-xs font-semibold text-slate-700">Brand Tone</label>
                    <select [(ngModel)]="a.tone" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none">
                      <option value="Friendly">Friendly</option>
                      <option value="Professional">Professional</option>
                    </select>
                  </div>
                </div>

                <div>
                  <label class="text-xs font-semibold text-slate-700">Persona Prompt & Behavioral Guidelines</label>
                  <textarea [(ngModel)]="a.systemPrompt" rows="5"
                    class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2.5 text-sm leading-relaxed focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none"></textarea>
                </div>

                <div class="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100" data-tour="ai-agent-save">
                  <label class="inline-flex items-center gap-2 text-sm cursor-pointer">
                    <input type="checkbox" [(ngModel)]="a.humanHandoffEnabled" class="h-4 w-4 accent-blue-600" />
                    <span class="font-medium text-slate-700">Smart Human Takeover (Pause AI when agent replies)</span>
                  </label>
                  <button (click)="saveAgent()" class="px-5 py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer transition">
                    Save Persona
                  </button>
                </div>
              }
            </div>
          }

          <!-- TAB 2: Q&A Knowledge (FAQ) -->
          @if (activeTab() === 'faq') {
            <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-5 shadow-xs" data-tour="ai-agent-kb">
              <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <div class="flex items-center gap-2">
                    <h2 class="font-bold text-slate-900 text-base sm:text-lg">Q&A Knowledge Base (FAQ)</h2>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-blue-100 text-blue-800">
                      {{ sources().length }} Sources active
                    </span>
                  </div>
                  <p class="text-xs text-slate-500 mt-0.5">Add FAQs, return policies, sizing guides, or store info for instant RAG retrieval.</p>
                </div>
                <button type="button" (click)="importFaqPresets()"
                  class="px-3.5 py-2 rounded-xl border border-blue-200 bg-blue-50 hover:bg-blue-100 text-blue-700 text-xs font-semibold cursor-pointer transition">
                  + Import BD Presets
                </button>
              </div>

              <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-3">
                <div class="text-xs font-bold uppercase tracking-wider text-slate-600">Add New Q&A / Document</div>
                <input [(ngModel)]="kbName" placeholder="Title (e.g. Return & Exchange Policy, Size Guide)"
                  class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none" />
                <textarea [(ngModel)]="kbContent" rows="4" placeholder="Paste Q&A, store policies, delivery rules, or product care instructions..."
                  class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500 outline-none"></textarea>
                <div class="flex justify-end">
                  <button (click)="addKnowledge()" [disabled]="!kbName.trim() || !kbContent.trim()"
                    class="px-5 py-2 rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-xs sm:text-sm font-semibold disabled:opacity-40 cursor-pointer transition">
                    + Index Knowledge Source
                  </button>
                </div>
              </div>

              <div class="divide-y divide-slate-200 border border-slate-200 rounded-xl overflow-hidden">
                @for (src of sources(); track src.id) {
                  <div class="p-4 flex items-center justify-between gap-3 bg-white hover:bg-slate-50/60 transition">
                    <div class="min-w-0">
                      <div class="font-semibold text-sm text-slate-900 truncate">{{ src.name }}</div>
                      <div class="text-xs text-slate-500 mt-0.5">
                        {{ src.sourceType }} · {{ src.chunkCount }} chunks ·
                        <span class="text-blue-700 font-semibold">{{ src.processingStatus }}</span>
                      </div>
                    </div>
                    <button (click)="deleteKnowledge(src.id)" class="shrink-0 text-xs font-semibold text-rose-600 hover:underline cursor-pointer">Delete</button>
                  </div>
                } @empty {
                  <div class="p-8 text-center text-sm text-slate-400">No knowledge sources added yet. Click <strong>+ Import BD Presets</strong> or add your first Q&A above.</div>
                }
              </div>
            </div>
          }

          <!-- TAB 3: Orders & MFS Policy -->
          @if (activeTab() === 'order-payment') {
            <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-5 shadow-xs">
              <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <div class="flex items-center gap-2">
                    <h2 class="font-bold text-slate-900 text-base sm:text-lg">Order Placement & Payment Rules</h2>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-blue-100 text-blue-800">
                      {{ policy.collectOrders ? 'COD Active' : 'Disabled' }}
                    </span>
                  </div>
                  <p class="text-xs text-slate-500 mt-0.5">Configure delivery charges, MFS numbers (bKash/Nagad), and payment rules synced to your AI.</p>
                </div>
              </div>

              <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 flex items-center justify-between gap-3">
                <div>
                  <div class="font-semibold text-sm text-slate-900">Do you collect payments / take orders?</div>
                  <div class="text-xs text-slate-500">Allow AI to collect customer address, confirm delivery charge & create orders</div>
                </div>
                <input type="checkbox" [(ngModel)]="policy.collectOrders" class="h-4 w-4 accent-blue-600" />
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                <div>
                  <label class="text-xs font-semibold text-slate-700">Payment Policy Mode</label>
                  <select [(ngModel)]="policy.paymentMode" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 outline-none">
                    <option value="Cash on Delivery (COD)">Cash on Delivery (COD)</option>
                    <option value="Delivery Charge Advance">Delivery Charge Advance</option>
                    <option value="100% Full Advance">100% Full Advance</option>
                  </select>
                </div>
                <div>
                  <label class="text-xs font-semibold text-slate-700">Home Delivery Hub</label>
                  <select [(ngModel)]="policy.hubCity" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 outline-none">
                    @for (d of bdDivisions; track d) {
                      <option [value]="d">{{ d }}</option>
                    }
                  </select>
                </div>
                <div>
                  <label class="text-xs font-semibold text-slate-700">Delivery Charge (Inside {{ policy.hubCity }}) ৳</label>
                  <input [(ngModel)]="policy.insideDhakaFee" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 outline-none" />
                </div>
                <div>
                  <label class="text-xs font-semibold text-slate-700">Delivery Charge (Outside {{ policy.hubCity }}) ৳</label>
                  <input [(ngModel)]="policy.outsideDhakaFee" type="number" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500/30 outline-none" />
                </div>
              </div>

              <div class="p-4 rounded-xl bg-blue-50/50 border border-blue-200/80 space-y-3">
                <div class="text-xs font-bold uppercase tracking-wider text-blue-800">MFS Payment Account (bKash / Nagad / Rocket)</div>
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <select [(ngModel)]="policy.mfsProvider" class="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm">
                    <option value="bKash">bKash</option>
                    <option value="Nagad">Nagad</option>
                    <option value="Rocket">Rocket</option>
                    <option value="Upay">Upay</option>
                    <option value="Bank Transfer">Bank Transfer</option>
                  </select>
                  <select [(ngModel)]="policy.mfsType" class="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm">
                    <option value="Personal">Personal (Send Money)</option>
                    <option value="Merchant">Merchant (Payment)</option>
                    <option value="Agent">Agent</option>
                  </select>
                  <input [(ngModel)]="policy.mfsNumber" placeholder="017XXXXXXXX" class="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm font-mono" />
                </div>
                <div>
                  <label class="text-xs font-semibold text-slate-700">Payment Note / Instructions</label>
                  <input [(ngModel)]="policy.paymentNote" placeholder="e.g. Please share last 4 digits of TrxID after sending."
                    class="mt-1 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm" />
                </div>
              </div>

              <div class="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100">
                <label class="inline-flex items-center gap-2 text-xs font-medium text-slate-700 cursor-pointer">
                  <input type="checkbox" [(ngModel)]="policy.freeDeliveryLeverage" class="accent-blue-600" />
                  <span>Allow Free Delivery as closing leverage on high-value orders</span>
                </label>
                <button type="button" (click)="saveOrderPolicy()"
                  class="px-5 py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer transition">
                  Save Order & Payment Policy
                </button>
              </div>
            </div>
          }

          <!-- TAB 4: AI Tools & Capabilities -->
          @if (activeTab() === 'tools') {
            <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-5 shadow-xs" data-tour="ai-agent-tools">
              <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 pb-4">
                <div>
                  <div class="flex items-center gap-2">
                    <h2 class="font-bold text-slate-900 text-base sm:text-lg">Event-Wise AI Capabilities & Tools</h2>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-blue-100 text-blue-800">
                      {{ agent()?.enabledTools?.length || 0 }} of {{ allTools.length }} Active
                    </span>
                  </div>
                  <p class="text-xs text-slate-500 mt-0.5">Enable or restrict which live business actions your AI agent is authorized to execute.</p>
                </div>
                <button (click)="saveAgent()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-xs sm:text-sm font-semibold shadow-xs cursor-pointer transition">
                  Save Tools
                </button>
              </div>

              @if (agent(); as a) {
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                  @for (meta of toolCards; track meta.code) {
                    <label class="p-4 rounded-xl border cursor-pointer transition flex items-start justify-between gap-3"
                      [class]="a.enabledTools.includes(meta.code) ? 'bg-blue-50/50 border-blue-300' : 'bg-slate-50/60 border-slate-200'">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span>{{ meta.icon }}</span>
                          <span class="font-bold text-sm text-slate-900">{{ meta.title }}</span>
                        </div>
                        <p class="text-xs text-slate-500 leading-relaxed">{{ meta.description }}</p>
                        <code class="inline-block text-[10px] px-1.5 py-0.5 rounded bg-white border border-slate-200 text-slate-600">{{ meta.code }}</code>
                      </div>
                      <input type="checkbox" [checked]="a.enabledTools.includes(meta.code)" (change)="toggleTool(meta.code)" class="mt-1 h-4 w-4 accent-blue-600 shrink-0" />
                    </label>
                  }
                </div>

                <!-- Built-in Multimodal Capabilities -->
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3.5 pt-2 border-t border-slate-100">
                  <div class="p-4 rounded-xl bg-gradient-to-r from-slate-50 to-blue-50/40 border border-blue-200/70 flex items-center justify-between">
                    <div>
                      <div class="font-bold text-sm text-slate-900">🖼️ Customer Image Vision</div>
                      <div class="text-xs text-slate-500">Reads customer product photos via gpt-5-mini Vision</div>
                    </div>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-blue-100 text-blue-800">Active</span>
                  </div>
                  <div class="p-4 rounded-xl bg-gradient-to-r from-slate-50 to-cyan-50/40 border border-cyan-200/70 flex items-center justify-between">
                    <div>
                      <div class="font-bold text-sm text-slate-900">🧾 Messenger Carousel & Receipt</div>
                      <div class="text-xs text-slate-500">Sends swipeable product frames & official Order Receipt cards</div>
                    </div>
                    <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-cyan-100 text-cyan-800">Active</span>
                  </div>
                </div>
              }
            </div>
          }

          <!-- TAB 5: Auto-Tags & Rules (ZiniChat /tags style) -->
          @if (activeTab() === 'tags') {
            <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-5 shadow-xs">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <div class="flex items-start gap-3">
                  <div class="h-10 w-10 rounded-xl bg-blue-50 border border-blue-200 text-blue-600 flex items-center justify-center text-lg shrink-0">🏷️</div>
                  <div>
                    <div class="flex flex-wrap items-center gap-2">
                      <h2 class="font-bold text-slate-900 text-base sm:text-lg">AI Response Tags & Rules</h2>
                      <span class="text-[11px] font-semibold px-2.5 py-0.5 rounded-full bg-blue-100 text-blue-800">
                        {{ activeTagCount() }} Tags active
                      </span>
                    </div>
                    <p class="text-xs text-slate-500 mt-0.5">Automatically handle and route conversations based on customer intent (e.g. Order Status, Urgent, Human Support).</p>
                  </div>
                </div>

                <button type="button" (click)="openTagModal()"
                  class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-xs sm:text-sm font-semibold shadow-xs cursor-pointer transition">
                  + Create New Tag
                </button>
              </div>

              <!-- Info Banner -->
              <div class="p-4 rounded-xl bg-slate-50 border border-slate-200/80 text-xs text-slate-600 leading-relaxed">
                <div class="font-bold text-slate-800 mb-1">How AI Response Tags & Rules Work</div>
                When a customer messages about a matching topic (e.g. Order Status, Pricing Inquiry, Human Support), the AI automatically follows the rule instruction below to reply accurately or escalate to a human agent.
              </div>

              <!-- 3-Column Tag Cards Grid -->
              <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
                @for (tag of tags(); track tag.id) {
                  <div class="rounded-2xl border p-4 flex flex-col justify-between space-y-3 transition"
                    [class]="tag.enabled ? 'bg-white border-slate-200 shadow-2xs' : 'bg-slate-50 border-slate-200/70 opacity-65'">
                    <div class="space-y-2">
                      <div class="flex items-center justify-between gap-2">
                        <div class="flex items-center gap-2 min-w-0">
                          <span class="h-2.5 w-2.5 rounded-full shrink-0" [class]="tagDotClass(tag.color)"></span>
                          <span class="font-bold text-sm text-slate-900 truncate">{{ tag.name }}</span>
                        </div>
                        <div class="flex items-center gap-1.5 shrink-0 text-xs">
                          <button type="button" (click)="openTagModal(tag)" title="Edit"
                            class="p-1.5 rounded-lg hover:bg-slate-100 text-slate-500 hover:text-blue-600 cursor-pointer">✏️</button>
                          <button type="button" (click)="deleteTag(tag.id)" title="Delete"
                            class="p-1.5 rounded-lg hover:bg-rose-50 text-slate-500 hover:text-rose-600 cursor-pointer">🗑️</button>
                        </div>
                      </div>
                      <p class="text-xs text-slate-600 leading-relaxed line-clamp-3">{{ tag.prompt }}</p>
                    </div>
                    <div class="pt-2 border-t border-slate-100 flex items-center justify-between text-[11px]">
                      <span class="text-slate-400 truncate">{{ tag.description || 'Auto AI Rule' }}</span>
                      <span class="font-semibold" [class]="tag.enabled ? 'text-blue-700' : 'text-slate-400'">
                        {{ tag.enabled ? 'Enabled' : 'Disabled' }}
                      </span>
                    </div>
                  </div>
                }
              </div>
            </div>
          }
        </div>

        <!-- Live Test Sandbox (Always Visible on Right) -->
        <div class="bg-gradient-to-br from-[#0B1938] to-[#112554] text-white rounded-2xl p-5 sm:p-6 flex flex-col justify-between space-y-4 shadow-md" data-tour="ai-agent-sandbox">
          <div class="space-y-3">
            <h2 class="font-bold text-white flex items-center gap-2">
              <span>🧪 Test AI Agent</span>
              <span class="text-[10px] font-mono bg-cyan-500/20 text-cyan-300 px-2 py-0.5 rounded-md border border-cyan-400/30">gpt-5-mini</span>
            </h2>
            <p class="text-xs text-slate-300">Try asking about your live products, stock, delivery policy, or tag rules in Bangla or English.</p>

            <div class="flex gap-2">
              <input [(ngModel)]="testPrompt" (keyup.enter)="runTest()"
                placeholder="e.g. Apnader black shirt ache?"
                class="flex-1 min-w-0 rounded-xl bg-white/10 border border-white/15 px-3 py-2 text-sm text-white placeholder:text-slate-400 outline-none focus:ring-2 focus:ring-cyan-400" />
              <button (click)="runTest()" [disabled]="testing()"
                class="shrink-0 px-3.5 py-2 rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 hover:from-cyan-300 hover:to-blue-400 text-slate-950 font-semibold text-sm disabled:opacity-50 cursor-pointer">
                {{ testing() ? '...' : 'Test' }}
              </button>
            </div>

            @if (testError()) {
              <div class="p-3 rounded-xl bg-rose-950/60 border border-rose-700 text-rose-200 text-xs">
                {{ testError() }}
              </div>
            }

            @if (testResult(); as res) {
              <div class="p-4 rounded-xl bg-white/8 border border-white/15 space-y-2.5 text-sm">
                <div class="text-cyan-50 whitespace-pre-wrap">{{ res.reply }}</div>
                @if (res.attachments && res.attachments.length > 0) {
                  <div class="grid grid-cols-2 gap-2 pt-1">
                    @for (att of res.attachments; track att.imageUrl) {
                      <div class="rounded-lg overflow-hidden border border-white/15 bg-slate-900">
                        <img [src]="att.imageUrl" [alt]="att.title" class="h-28 w-full object-cover" />
                        <div class="px-2 py-1 text-[11px] text-slate-300 truncate">{{ att.title }}</div>
                      </div>
                    }
                  </div>
                }
                <div class="pt-2 border-t border-white/10 flex flex-wrap gap-1.5 text-[11px]">
                  <span class="px-2 py-0.5 rounded bg-white/10 text-slate-200">{{ res.provider }} / {{ res.model }}</span>
                  <span class="px-2 py-0.5 rounded bg-white/10 text-slate-200">{{ res.inputTokens + res.outputTokens }} tokens</span>
                  @for (t of res.toolsInvoked; track t) {
                    <span class="px-2 py-0.5 rounded bg-cyan-500/20 text-cyan-200 font-mono">tool: {{ t }}</span>
                  }
                  @if (res.escalatedToHuman) {
                    <span class="px-2 py-0.5 rounded bg-amber-500/20 text-amber-300">Escalated to Human</span>
                  }
                </div>
              </div>
            }
          </div>
        </div>
      </div>
    </div>

    <!-- Create / Edit Tag Modal -->
    @if (showTagModal()) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-xs flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
          <h2 class="font-bold text-slate-900 text-lg">{{ editingTagId() ? 'Edit Response Tag' : 'Create New Tag' }}</h2>
          <div class="space-y-3 text-sm">
            <div>
              <label class="text-xs font-semibold text-slate-700">Tag Name</label>
              <input [(ngModel)]="tagForm.name" placeholder="e.g. Urgent Support, VIP Order"
                class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700 block mb-1.5">Color</label>
              <div class="flex gap-2">
                @for (c of tagColors; track c) {
                  <button type="button" (click)="tagForm.color = c"
                    class="h-7 w-7 rounded-full border-2 cursor-pointer transition"
                    [class]="tagDotClass(c) + (tagForm.color === c ? ' ring-2 ring-offset-2 ring-blue-600 border-white' : ' border-transparent')"></button>
                }
              </div>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Description (Optional)</label>
              <input [(ngModel)]="tagForm.description" placeholder="Short description of when this applies"
                class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <label class="inline-flex items-center gap-2 text-xs font-semibold text-slate-700 cursor-pointer">
              <input type="checkbox" [(ngModel)]="tagForm.enabled" class="accent-blue-600" />
              <span>Enabled (AI will ignore disabled tags)</span>
            </label>
            <div>
              <label class="text-xs font-semibold text-slate-700">Auto AI Tagging Prompt</label>
              <textarea [(ngModel)]="tagForm.prompt" rows="3"
                placeholder="The AI will read this instruction and follow it for matching conversations."
                class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-xs focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500"></textarea>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <button type="button" (click)="showTagModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button type="button" (click)="saveTag()" [disabled]="!tagForm.name.trim()"
              class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold disabled:opacity-50 cursor-pointer transition">
              Save Tag
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class AiAgentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly tour = inject(GuidedTourService);

  activeTab = signal<TrainingTab>('persona');
  agent = signal<AiAgent | null>(null);
  sources = signal<KnowledgeSource[]>([]);
  testResult = signal<AiTestResponse | null>(null);
  testError = signal<string | null>(null);
  testing = signal(false);
  savedBanner = signal(false);

  tags = signal<AiTagRule[]>(this.loadStoredTags());
  showTagModal = signal(false);
  editingTagId = signal<string | null>(null);
  tagForm: Omit<AiTagRule, 'id'> = { name: '', color: 'blue', description: '', prompt: '', enabled: true };
  readonly tagColors: AiTagRule['color'][] = ['teal', 'blue', 'rose', 'amber', 'purple'];

  policy: OrderPolicyConfig = this.loadStoredPolicy();
  readonly bdDivisions = ['Dhaka', 'Chattogram', 'Rajshahi', 'Khulna', 'Barishal', 'Sylhet', 'Rangpur', 'Mymensingh'];

  testPrompt = 'Apnader black color-er shirt ache?';
  kbName = '';
  kbContent = '';

  readonly tabs: { id: TrainingTab; label: string; icon: string }[] = [
    { id: 'persona', label: 'Persona', icon: '🤖' },
    { id: 'faq', label: 'Q&A Knowledge', icon: '📚' },
    { id: 'order-payment', label: 'Orders & MFS', icon: '💳' },
    { id: 'tools', label: 'AI Tools', icon: '🛠️' },
    { id: 'tags', label: 'Tags & Rules', icon: '🏷️' }
  ];

  readonly allTools = [
    'search_products',
    'get_product_details',
    'check_inventory',
    'get_order_status',
    'create_lead',
    'create_order',
    'assign_human_agent',
    'add_customer_note'
  ];

  readonly toolCards = [
    { code: 'search_products', icon: '🔍', title: 'Catalog Search', description: 'Searches active products by keyword, color, or size and sends photos.' },
    { code: 'get_product_details', icon: '📦', title: 'Product Details', description: 'Fetches full product description, variants, and pricing.' },
    { code: 'check_inventory', icon: '📊', title: 'Live Stock Check', description: 'Checks exact available quantity per size & color variant.' },
    { code: 'create_order', icon: '🧾', title: 'In-Chat Order Placement', description: 'Creates real orders and sends an official Messenger Receipt Card.' },
    { code: 'get_order_status', icon: '🚚', title: 'Order Status Lookup', description: 'Lets customers check live order status using Order Number.' },
    { code: 'create_lead', icon: '🎯', title: 'Auto Lead Capture', description: 'Saves interested customer phone numbers and product interest.' },
    { code: 'assign_human_agent', icon: '🙋', title: 'Human Escalation', description: 'Switches conversation to Human Handling for sensitive requests.' },
    { code: 'add_customer_note', icon: '📝', title: 'Internal CRM Notes', description: 'Adds private notes for your sales & support team inside Inbox.' }
  ];

  activeTagCount = computed(() => this.tags().filter((t) => t.enabled).length);

  readinessPercent = computed(() => {
    let score = 0;
    if (this.agent()?.systemPrompt?.trim()) score += 25;
    if (this.sources().length > 0) score += 25;
    if ((this.agent()?.enabledTools?.length ?? 0) >= 2) score += 20;
    if (this.activeTagCount() > 0) score += 15;
    if (this.policy.insideDhakaFee > 0) score += 15;
    return Math.min(100, score);
  });

  ngOnInit(): void {
    this.api.getAiAgents().subscribe((list) => {
      if (list.length > 0) this.agent.set({ ...list[0], enabledTools: [...list[0].enabledTools] });
      this.tour.autoStartPageTour('ai-agents');
    });
    this.loadKnowledge();
  }

  isTabComplete(tab: TrainingTab): boolean {
    switch (tab) {
      case 'persona': return Boolean(this.agent()?.systemPrompt?.trim());
      case 'faq': return this.sources().length > 0;
      case 'order-payment': return this.policy.insideDhakaFee > 0;
      case 'tools': return (this.agent()?.enabledTools?.length ?? 0) >= 2;
      case 'tags': return this.activeTagCount() > 0;
    }
  }

  loadKnowledge() {
    this.api.getKnowledgeSources().subscribe((list) => this.sources.set(list));
  }

  loadDefaultPersona() {
    const a = this.agent();
    if (!a) return;
    a.systemPrompt =
      'You are the AI Sales Assistant for our Bangladeshi F-commerce store. Reply politely in natural Bangla (or English if the customer writes in English). Always call search_products and check_inventory before quoting prices or stock. Never invent prices or stock.';
  }

  toggleTool(tool: string) {
    const cur = this.agent();
    if (!cur) return;
    const exists = cur.enabledTools.includes(tool);
    cur.enabledTools = exists ? cur.enabledTools.filter((t) => t !== tool) : [...cur.enabledTools, tool];
  }

  saveAgent() {
    const a = this.agent();
    if (!a) return;
    this.api.updateAiAgent(a.id, a).subscribe((updated) => {
      this.agent.set(updated);
      this.flashSaved();
    });
  }

  runTest() {
    const a = this.agent();
    if (!a || !this.testPrompt.trim()) return;
    this.testing.set(true);
    this.testError.set(null);
    this.api.testAiAgent(a.id, this.testPrompt.trim()).subscribe({
      next: (res) => {
        this.testResult.set(res);
        this.testing.set(false);
      },
      error: (err) => {
        this.testError.set(err?.error?.message ?? 'Failed to call AI Agent. Check API logs.');
        this.testing.set(false);
      }
    });
  }

  addKnowledge() {
    if (!this.kbName.trim() || !this.kbContent.trim()) return;
    this.api.createKnowledgeSource({ name: this.kbName.trim(), sourceType: 'Faq', content: this.kbContent.trim() }).subscribe(() => {
      this.kbName = '';
      this.kbContent = '';
      this.loadKnowledge();
      this.flashSaved();
    });
  }

  importFaqPresets() {
    this.api.createKnowledgeSource({
      name: 'BD Store Delivery & Return FAQ',
      sourceType: 'Faq',
      content:
        'Delivery Charge: Inside Dhaka ৳70 (24-48 hours), Outside Dhaka ৳130 (2-4 days via Steadfast/Pathao). Payment Methods: Cash on Delivery (COD), bKash, Nagad. Return Policy: Customers can check the product in front of the delivery rider; size exchange within 3 days with intact tags.'
    }).subscribe(() => {
      this.loadKnowledge();
      this.flashSaved();
    });
  }

  deleteKnowledge(id: string) {
    this.api.deleteKnowledgeSource(id).subscribe(() => this.loadKnowledge());
  }

  saveOrderPolicy() {
    try { localStorage.setItem(POLICY_STORAGE_KEY, JSON.stringify(this.policy)); } catch {}
    const existing = this.sources().find((s) => s.name === 'Order & Payment Policy');
    const summary =
      `Order Collection: ${this.policy.collectOrders ? 'Enabled' : 'Disabled'}. ` +
      `Payment Policy: ${this.policy.paymentMode}. ` +
      `Inside ${this.policy.hubCity} Delivery: ৳${this.policy.insideDhakaFee}, Outside ${this.policy.hubCity}: ৳${this.policy.outsideDhakaFee}. ` +
      `MFS Account: ${this.policy.mfsProvider} (${this.policy.mfsType}) ${this.policy.mfsNumber || 'N/A'}. ` +
      `${this.policy.paymentNote} ` +
      `${this.policy.freeDeliveryLeverage ? 'Free delivery may be offered for high-value orders.' : ''}`;

    const createNew = () => {
      this.api.createKnowledgeSource({ name: 'Order & Payment Policy', sourceType: 'Policy', content: summary }).subscribe(() => {
        this.loadKnowledge();
        this.flashSaved();
      });
    };

    if (existing) {
      this.api.deleteKnowledgeSource(existing.id).subscribe({ next: createNew, error: createNew });
    } else {
      createNew();
    }
  }

  openTagModal(tag?: AiTagRule) {
    if (tag) {
      this.editingTagId.set(tag.id);
      this.tagForm = { name: tag.name, color: tag.color, description: tag.description, prompt: tag.prompt, enabled: tag.enabled };
    } else {
      this.editingTagId.set(null);
      this.tagForm = { name: '', color: 'blue', description: '', prompt: '', enabled: true };
    }
    this.showTagModal.set(true);
  }

  saveTag() {
    if (!this.tagForm.name.trim()) return;
    const editId = this.editingTagId();
    const list = this.tags();
    const next = editId
      ? list.map((t) => (t.id === editId ? { ...t, ...this.tagForm } : t))
      : [...list, { id: `tag-${Date.now()}`, ...this.tagForm }];

    this.tags.set(next);
    this.showTagModal.set(false);
    this.persistAndSyncTags(next);
  }

  deleteTag(id: string) {
    const next = this.tags().filter((t) => t.id !== id);
    this.tags.set(next);
    this.persistAndSyncTags(next);
  }

  tagDotClass(color: AiTagRule['color']): string {
    switch (color) {
      case 'teal': return 'bg-teal-500';
      case 'rose': return 'bg-rose-500';
      case 'amber': return 'bg-amber-500';
      case 'purple': return 'bg-purple-500';
      default: return 'bg-blue-600';
    }
  }

  private persistAndSyncTags(list: AiTagRule[]) {
    try { localStorage.setItem(TAG_STORAGE_KEY, JSON.stringify(list)); } catch {}
    const active = list.filter((t) => t.enabled && t.prompt.trim());
    const existing = this.sources().find((s) => s.name === 'AI Response Tags & Routing Rules');
    const content = active.map((t) => `[${t.name}] ${t.prompt}`).join('\n');

    const syncCreate = () => {
      if (!content) {
        this.loadKnowledge();
        this.flashSaved();
        return;
      }
      this.api.createKnowledgeSource({ name: 'AI Response Tags & Routing Rules', sourceType: 'Policy', content }).subscribe(() => {
        this.loadKnowledge();
        this.flashSaved();
      });
    };

    if (existing) {
      this.api.deleteKnowledgeSource(existing.id).subscribe({ next: syncCreate, error: syncCreate });
    } else {
      syncCreate();
    }
  }

  private loadStoredTags(): AiTagRule[] {
    try {
      const raw = localStorage.getItem(TAG_STORAGE_KEY);
      if (raw) return JSON.parse(raw) as AiTagRule[];
    } catch {}
    return DEFAULT_TAGS;
  }

  private loadStoredPolicy(): OrderPolicyConfig {
    try {
      const raw = localStorage.getItem(POLICY_STORAGE_KEY);
      if (raw) return JSON.parse(raw) as OrderPolicyConfig;
    } catch {}
    return {
      collectOrders: true,
      paymentMode: 'Cash on Delivery (COD)',
      hubCity: 'Dhaka',
      insideDhakaFee: 70,
      outsideDhakaFee: 130,
      freeDeliveryLeverage: false,
      mfsProvider: 'bKash',
      mfsType: 'Personal',
      mfsNumber: '',
      paymentNote: 'Please share the last 4 digits of your bKash/Nagad transaction ID.'
    };
  }

  private flashSaved() {
    this.savedBanner.set(true);
    setTimeout(() => this.savedBanner.set(false), 2500);
  }
}
