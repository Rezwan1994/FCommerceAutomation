import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import { AiAgent, AiTestResponse, KnowledgeSource } from '../../core/models/api.models';

@Component({
  selector: 'app-ai-agents',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 w-full space-y-6">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">AI Customer Agent & Knowledge Base</h1>
          <p class="text-sm text-slate-500">Powered by Azure OpenAI <code class="text-blue-700 font-semibold">gpt-5-mini</code> with controlled live business tools</p>
        </div>
        <button
          type="button"
          (click)="tour.startTour('ai-agents')"
          class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-amber-50 via-sky-50 to-cyan-50 hover:from-amber-100/80 hover:to-cyan-100/80 border border-cyan-200/80 text-slate-800 text-sm font-semibold shadow-2xs transition cursor-pointer">
          <span>✨</span>
          <span>Guide Tour</span>
        </button>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <!-- Agent Config -->
        <div class="lg:col-span-2 bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-4 shadow-xs" data-tour="ai-agent-config">
          <div class="flex items-center justify-between">
            <h2 class="font-bold text-slate-900">Agent Configuration</h2>
            @if (savedBanner()) {
              <span class="text-xs font-semibold text-blue-700 bg-blue-50 border border-blue-200 px-2.5 py-1 rounded-full">Saved!</span>
            }
          </div>

          @if (agent(); as a) {
            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div>
                <label class="text-xs font-semibold text-slate-700">Agent Name</label>
                <input [(ngModel)]="a.name" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Language</label>
                <select [(ngModel)]="a.language" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
                  <option value="Both">Bangla & English (Both)</option>
                  <option value="Bangla">Bangla Only</option>
                  <option value="English">English Only</option>
                </select>
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Brand Tone</label>
                <select [(ngModel)]="a.tone" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
                  <option value="Friendly">Friendly</option>
                  <option value="Professional">Professional</option>
                </select>
              </div>
            </div>

            <div>
              <label class="text-xs font-semibold text-slate-700">System Instructions</label>
              <textarea [(ngModel)]="a.systemPrompt" rows="4"
                class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"></textarea>
            </div>

            <div data-tour="ai-agent-tools">
              <label class="text-xs font-semibold text-slate-700 block mb-2">Authorized Business Tools</label>
              <div class="flex flex-wrap gap-2">
                @for (tool of allTools; track tool) {
                  <label class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl border text-xs font-mono cursor-pointer transition-colors"
                    [class]="a.enabledTools.includes(tool) ? 'bg-blue-50 border-blue-300 text-blue-800' : 'bg-slate-50 border-slate-200 text-slate-500'">
                    <input type="checkbox" [checked]="a.enabledTools.includes(tool)" (change)="toggleTool(tool)" class="accent-blue-600" />
                    {{ tool }}
                  </label>
                }
              </div>
            </div>

            <div class="flex flex-wrap items-center justify-between gap-3 pt-2" data-tour="ai-agent-save">
              <div class="flex flex-wrap items-center gap-5 text-sm">
                <label class="inline-flex items-center gap-2 cursor-pointer">
                  <input type="checkbox" [(ngModel)]="a.isEnabled" class="accent-blue-600" />
                  <span>Agent Enabled</span>
                </label>
                <label class="inline-flex items-center gap-2 cursor-pointer">
                  <input type="checkbox" [(ngModel)]="a.humanHandoffEnabled" class="accent-blue-600" />
                  <span>Human Handoff</span>
                </label>
              </div>
              <button (click)="saveAgent()" class="px-5 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer">
                Save Agent
              </button>
            </div>
          }
        </div>

        <!-- Live Test Sandbox -->
        <div class="bg-gradient-to-br from-[#0B1938] to-[#112554] text-white rounded-2xl p-5 sm:p-6 flex flex-col justify-between space-y-4 shadow-md" data-tour="ai-agent-sandbox">
          <div class="space-y-3">
            <h2 class="font-bold text-white flex items-center gap-2">
              <span>🧪 Test AI Agent</span>
              <span class="text-[10px] font-mono bg-cyan-500/20 text-cyan-300 px-2 py-0.5 rounded-md border border-cyan-400/30">gpt-5-mini</span>
            </h2>
            <p class="text-xs text-slate-300">Try asking about your live products, stock, or delivery policy in Bangla or English.</p>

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

      <!-- Knowledge Base Section -->
      <div class="bg-white rounded-2xl border border-slate-200/80 p-5 sm:p-6 space-y-4 shadow-xs" data-tour="ai-agent-kb">
        <h2 class="font-bold text-slate-900">Knowledge Base (FAQs, Policies & Store Info)</h2>
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div class="space-y-3">
            <input [(ngModel)]="kbName" placeholder="Document Title (e.g. Delivery & Return Policy)"
              class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            <textarea [(ngModel)]="kbContent" rows="4" placeholder="Paste FAQ text, store policies, bKash instructions..."
              class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"></textarea>
            <button (click)="addKnowledge()" [disabled]="!kbName.trim() || !kbContent.trim()"
              class="w-full py-2.5 rounded-xl bg-[#0B1938] hover:bg-[#132C63] text-white text-sm font-semibold disabled:opacity-40 cursor-pointer">
              + Index Knowledge Source
            </button>
          </div>

          <div class="lg:col-span-2 divide-y divide-slate-200 border border-slate-200 rounded-xl overflow-hidden">
            @for (src of sources(); track src.id) {
              <div class="p-4 flex items-center justify-between gap-3 bg-white">
                <div class="min-w-0">
                  <div class="font-semibold text-sm text-slate-900 truncate">{{ src.name }}</div>
                  <div class="text-xs text-slate-500 mt-0.5">
                    {{ src.sourceType }} · {{ src.chunkCount }} chunks ·
                    <span class="text-blue-700 font-semibold">{{ src.processingStatus }}</span>
                  </div>
                </div>
                <button (click)="deleteKnowledge(src.id)" class="shrink-0 text-xs text-rose-600 hover:underline cursor-pointer">Delete</button>
              </div>
            } @empty {
              <div class="p-6 text-center text-sm text-slate-400">No knowledge sources added yet.</div>
            }
          </div>
        </div>
      </div>
    </div>
  `
})
export class AiAgentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly tour = inject(GuidedTourService);

  agent = signal<AiAgent | null>(null);
  sources = signal<KnowledgeSource[]>([]);
  testResult = signal<AiTestResponse | null>(null);
  testError = signal<string | null>(null);
  testing = signal(false);
  savedBanner = signal(false);

  testPrompt = 'Apnader black color-er shirt ache?';
  kbName = '';
  kbContent = '';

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

  ngOnInit(): void {
    this.api.getAiAgents().subscribe((list) => {
      if (list.length > 0) this.agent.set({ ...list[0], enabledTools: [...list[0].enabledTools] });
      this.tour.autoStartPageTour('ai-agents');
    });
    this.loadKnowledge();
  }

  loadKnowledge() {
    this.api.getKnowledgeSources().subscribe((list) => this.sources.set(list));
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
      this.savedBanner.set(true);
      setTimeout(() => this.savedBanner.set(false), 2500);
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
    });
  }

  deleteKnowledge(id: string) {
    this.api.deleteKnowledgeSource(id).subscribe(() => this.loadKnowledge());
  }
}
