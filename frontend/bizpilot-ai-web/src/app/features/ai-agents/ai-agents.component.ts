import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { AiAgent, AiTestResponse, KnowledgeSource } from '../../core/models/api.models';

@Component({
  selector: 'app-ai-agents',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex items-center justify-between">
        <div>
          <h1 class="text-2xl font-bold text-slate-900">AI Customer Agent & Knowledge Base</h1>
          <p class="text-sm text-slate-500">Powered by Azure OpenAI <code class="text-emerald-700 font-semibold">gpt-5-mini</code> with controlled live business tools</p>
        </div>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <!-- Agent Config -->
        <div class="lg:col-span-2 bg-white rounded-xl border border-slate-200 p-6 space-y-4">
          <div class="flex items-center justify-between">
            <h2 class="font-bold text-slate-900">Agent Configuration</h2>
            @if (savedBanner()) {
              <span class="text-xs font-semibold text-emerald-700 bg-emerald-50 px-2.5 py-1 rounded-full">Saved!</span>
            }
          </div>

          @if (agent(); as a) {
            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div>
                <label class="text-xs font-semibold text-slate-700">Agent Name</label>
                <input [(ngModel)]="a.name" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Language</label>
                <select [(ngModel)]="a.language" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm">
                  <option value="Both">Bangla & English (Both)</option>
                  <option value="Bangla">Bangla Only</option>
                  <option value="English">English Only</option>
                </select>
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Brand Tone</label>
                <select [(ngModel)]="a.tone" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm">
                  <option value="Friendly">Friendly</option>
                  <option value="Professional">Professional</option>
                </select>
              </div>
            </div>

            <div>
              <label class="text-xs font-semibold text-slate-700">System Instructions</label>
              <textarea [(ngModel)]="a.systemPrompt" rows="4"
                class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"></textarea>
            </div>

            <div>
              <label class="text-xs font-semibold text-slate-700 block mb-2">Authorized Business Tools</label>
              <div class="flex flex-wrap gap-2">
                @for (tool of allTools; track tool) {
                  <label class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border text-xs font-mono cursor-pointer"
                    [class]="a.enabledTools.includes(tool) ? 'bg-emerald-50 border-emerald-300 text-emerald-800' : 'bg-slate-50 border-slate-200 text-slate-500'">
                    <input type="checkbox" [checked]="a.enabledTools.includes(tool)" (change)="toggleTool(tool)" class="accent-emerald-600" />
                    {{ tool }}
                  </label>
                }
              </div>
            </div>

            <div class="flex items-center justify-between pt-2">
              <div class="flex items-center gap-5 text-sm">
                <label class="inline-flex items-center gap-2 cursor-pointer">
                  <input type="checkbox" [(ngModel)]="a.isEnabled" class="accent-emerald-600" />
                  <span>Agent Enabled</span>
                </label>
                <label class="inline-flex items-center gap-2 cursor-pointer">
                  <input type="checkbox" [(ngModel)]="a.humanHandoffEnabled" class="accent-emerald-600" />
                  <span>Human Handoff</span>
                </label>
              </div>
              <button (click)="saveAgent()" class="px-5 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold cursor-pointer">
                Save Agent
              </button>
            </div>
          }
        </div>

        <!-- Live Test Sandbox -->
        <div class="bg-slate-900 text-white rounded-xl p-6 flex flex-col justify-between space-y-4">
          <div class="space-y-3">
            <h2 class="font-bold text-white flex items-center gap-2">
              <span>🧪 Test AI Agent</span>
              <span class="text-[10px] font-mono bg-emerald-500/20 text-emerald-300 px-2 py-0.5 rounded">gpt-5-mini</span>
            </h2>
            <p class="text-xs text-slate-400">Try asking about your live products, stock, or delivery policy in Bangla or English.</p>

            <div class="flex gap-2">
              <input [(ngModel)]="testPrompt" (keyup.enter)="runTest()"
                placeholder="e.g. Apnader black shirt ache?"
                class="flex-1 rounded-lg bg-slate-800 border border-slate-700 px-3 py-2 text-sm text-white outline-none focus:ring-2 focus:ring-emerald-500" />
              <button (click)="runTest()" [disabled]="testing()"
                class="px-3.5 py-2 rounded-lg bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-semibold text-sm disabled:opacity-50 cursor-pointer">
                {{ testing() ? '...' : 'Test' }}
              </button>
            </div>

            @if (testError()) {
              <div class="p-3 rounded-xl bg-rose-950/60 border border-rose-700 text-rose-200 text-xs">
                {{ testError() }}
              </div>
            }

            @if (testResult(); as res) {
              <div class="p-4 rounded-xl bg-slate-800 border border-slate-700 space-y-2.5 text-sm">
                <div class="text-emerald-100 whitespace-pre-wrap">{{ res.reply }}</div>
                @if (res.attachments && res.attachments.length > 0) {
                  <div class="grid grid-cols-2 gap-2 pt-1">
                    @for (att of res.attachments; track att.imageUrl) {
                      <div class="rounded-lg overflow-hidden border border-slate-700 bg-slate-900">
                        <img [src]="att.imageUrl" [alt]="att.title" class="h-28 w-full object-cover" />
                        <div class="px-2 py-1 text-[11px] text-slate-300 truncate">{{ att.title }}</div>
                      </div>
                    }
                  </div>
                }
                <div class="pt-2 border-t border-slate-700 flex flex-wrap gap-1.5 text-[11px]">
                  <span class="px-2 py-0.5 rounded bg-slate-700 text-slate-300">{{ res.provider }} / {{ res.model }}</span>
                  <span class="px-2 py-0.5 rounded bg-slate-700 text-slate-300">{{ res.inputTokens + res.outputTokens }} tokens</span>
                  @for (t of res.toolsInvoked; track t) {
                    <span class="px-2 py-0.5 rounded bg-emerald-500/20 text-emerald-300 font-mono">tool: {{ t }}</span>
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
      <div class="bg-white rounded-xl border border-slate-200 p-6 space-y-4">
        <h2 class="font-bold text-slate-900">Knowledge Base (FAQs, Policies & Store Info)</h2>
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div class="space-y-3">
            <input [(ngModel)]="kbName" placeholder="Document Title (e.g. Delivery & Return Policy)"
              class="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            <textarea [(ngModel)]="kbContent" rows="4" placeholder="Paste FAQ text, store policies, bKash instructions..."
              class="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"></textarea>
            <button (click)="addKnowledge()" [disabled]="!kbName.trim() || !kbContent.trim()"
              class="w-full py-2 rounded-lg bg-slate-900 hover:bg-slate-800 text-white text-sm font-semibold disabled:opacity-40 cursor-pointer">
              + Index Knowledge Source
            </button>
          </div>

          <div class="lg:col-span-2 divide-y divide-slate-200 border border-slate-200 rounded-xl overflow-hidden">
            @for (src of sources(); track src.id) {
              <div class="p-4 flex items-center justify-between bg-white">
                <div>
                  <div class="font-semibold text-sm text-slate-900">{{ src.name }}</div>
                  <div class="text-xs text-slate-500 mt-0.5">
                    {{ src.sourceType }} · {{ src.chunkCount }} chunks ·
                    <span class="text-emerald-700 font-medium">{{ src.processingStatus }}</span>
                  </div>
                </div>
                <button (click)="deleteKnowledge(src.id)" class="text-xs text-rose-600 hover:underline cursor-pointer">Delete</button>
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
