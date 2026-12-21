import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { InboxHubService } from '../../core/services/inbox-hub.service';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import {
  ConnectedChannel,
  ConversationDetail,
  ConversationListItem
} from '../../core/models/api.models';

@Component({
  selector: 'app-inbox',
  standalone: true,
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="flex h-[calc(100vh-3.5rem)] lg:h-screen bg-white overflow-hidden">
      <!-- LEFT PANEL: Conversation List -->
      <div
        class="w-full lg:w-80 shrink-0 border-r border-slate-200 flex-col bg-slate-50/70"
        [class]="mobilePanel() === 'list' ? 'flex' : 'hidden lg:flex'">
        <div class="p-4 border-b border-slate-200 bg-white space-y-3">
          <div class="flex items-center justify-between gap-2">
            <h1 class="font-bold text-slate-900">Unified Inbox</h1>
            <div class="flex items-center gap-1.5">
              <button
                type="button"
                (click)="tour.startTour('inbox')"
                title="Guide Tour"
                class="text-xs px-2 py-1.5 rounded-xl bg-gradient-to-r from-amber-50 to-cyan-50 hover:from-amber-100/80 hover:to-cyan-100/80 text-slate-700 font-semibold border border-cyan-200/80 cursor-pointer transition-colors">
                ✨ Tour
              </button>
              <button
                (click)="showSimulator.set(true)"
                data-tour="inbox-simulate"
                class="text-xs px-2.5 py-1.5 rounded-xl bg-blue-50 hover:bg-blue-100 text-blue-700 font-semibold border border-blue-200 cursor-pointer transition-colors">
                + Simulate FB Msg
              </button>
            </div>
          </div>
          <div class="space-y-2.5" data-tour="inbox-filters">
            <input
              [(ngModel)]="searchQuery"
              (ngModelChange)="loadConversations()"
              placeholder="Search customer or message..."
              class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm focus:bg-white focus:ring-2 focus:ring-blue-500 outline-none" />
            <div class="flex gap-1 text-xs">
              @for (f of [{id: '', label: 'All'}, {id: 'mine', label: 'Assigned'}, {id: 'unassigned', label: 'Unassigned'}]; track f.id) {
                <button
                  (click)="filterMode.set(f.id); loadConversations()"
                  class="flex-1 py-1.5 rounded-lg font-medium cursor-pointer transition-colors"
                  [class]="filterMode() === f.id ? 'bg-[#0B1938] text-white' : 'bg-slate-100 text-slate-600 hover:bg-slate-200'">
                  {{ f.label }}
                </button>
              }
            </div>
          </div>
        </div>

        <div class="flex-1 overflow-y-auto divide-y divide-slate-200/70" data-tour="inbox-list">
          @for (c of conversations(); track c.id) {
            <button
              (click)="openConversation(c.id)"
              class="w-full text-left px-4 py-3.5 hover:bg-white transition-colors cursor-pointer"
              [class]="selected()?.summary?.id === c.id ? 'bg-white border-l-4 border-blue-600' : ''">
              <div class="flex items-center justify-between gap-2">
                <span class="font-semibold text-sm text-slate-900 truncate">{{ c.customer.displayName }}</span>
                <span class="text-[11px] text-slate-400 shrink-0">{{ c.lastMessageAt | date:'shortTime' }}</span>
              </div>
              <p class="text-xs text-slate-500 truncate mt-1">{{ c.lastMessagePreview || 'No messages yet' }}</p>
              <div class="flex items-center justify-between mt-2">
                <span class="text-[10px] font-semibold px-2 py-0.5 rounded-full"
                  [class]="c.handlingMode === 'AiEnabled' ? 'bg-blue-50 text-blue-700 border border-blue-100' : (c.handlingMode === 'AiPaused' ? 'bg-amber-50 text-amber-800 border border-amber-200' : 'bg-indigo-50 text-indigo-800 border border-indigo-100')">
                  {{ c.handlingMode === 'AiEnabled' ? '🤖 AI Active' : (c.handlingMode === 'AiPaused' ? '⏸ AI Paused' : '👤 Human Handling') }}
                </span>
                @if (c.unreadCount > 0) {
                  <span class="h-5 min-w-5 px-1.5 rounded-full bg-blue-600 text-white text-[11px] font-bold flex items-center justify-center">
                    {{ c.unreadCount }}
                  </span>
                }
              </div>
            </button>
          } @empty {
            <div class="p-8 text-center text-sm text-slate-400">
              No conversations yet. Click <strong>+ Simulate FB Msg</strong> to test Messenger + AI!
            </div>
          }
        </div>
      </div>

      <!-- CENTER PANEL: Message Thread & Composer -->
      <div
        class="flex-1 flex-col min-w-0 bg-slate-50"
        data-tour="inbox-thread"
        [class]="mobilePanel() === 'chat' ? 'flex' : 'hidden lg:flex'">
        @if (selected(); as detail) {
          <!-- Top Bar -->
          <div class="px-3 sm:px-6 py-3 bg-white border-b border-slate-200 flex flex-wrap items-center justify-between gap-2.5">
            <div class="flex items-center gap-2.5 min-w-0">
              <button
                type="button"
                (click)="mobilePanel.set('list')"
                class="lg:hidden p-1.5 rounded-lg bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-semibold cursor-pointer">
                ← Back
              </button>
              <div class="min-w-0">
                <div class="font-bold text-slate-900 flex items-center gap-2 flex-wrap">
                  <span class="truncate">{{ detail.summary.customer.displayName }}</span>
                  <span class="text-[11px] font-medium px-2 py-0.5 rounded-full bg-blue-50 text-blue-700 border border-blue-100">{{ detail.summary.channelName }}</span>
                </div>
                <div class="text-xs text-slate-500">
                  Status: <strong>{{ detail.summary.status }}</strong> · Mode: <strong>{{ detail.summary.handlingMode }}</strong>
                </div>
              </div>
            </div>

            <div class="flex items-center gap-2 flex-wrap">
              @if (detail.summary.handlingMode === 'AiEnabled') {
                <button (click)="pauseAi()" class="px-2.5 py-1.5 rounded-lg bg-amber-50 hover:bg-amber-100 border border-amber-200 text-amber-800 text-xs font-semibold cursor-pointer">
                  ⏸ Pause AI
                </button>
              } @else {
                <button (click)="resumeAi()" class="px-2.5 py-1.5 rounded-lg bg-blue-50 hover:bg-blue-100 border border-blue-200 text-blue-700 text-xs font-semibold cursor-pointer">
                  🤖 Resume AI
                </button>
              }

              <select
                [ngModel]="detail.summary.status"
                (ngModelChange)="changeStatus($event)"
                class="text-xs rounded-lg border border-slate-200 px-2.5 py-1.5 bg-white font-medium">
                <option value="Open">Open</option>
                <option value="Pending">Pending</option>
                <option value="Resolved">Resolved</option>
                <option value="Archived">Archived</option>
              </select>

              <button
                type="button"
                (click)="mobilePanel.set('info')"
                class="lg:hidden px-2.5 py-1.5 rounded-lg bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-semibold cursor-pointer">
                Profile
              </button>
            </div>
          </div>

          <!-- Messages -->
          <div class="flex-1 overflow-y-auto p-4 sm:p-6 space-y-3">
            @for (m of detail.messages; track m.id) {
              <div class="flex" [class]="m.direction === 'Outbound' ? 'justify-end' : 'justify-start'">
                <div class="max-w-[85%] sm:max-w-lg rounded-2xl px-4 py-2.5 shadow-2xs"
                  [class]="m.direction === 'Inbound'
                    ? 'bg-white border border-slate-200 text-slate-800 rounded-tl-sm'
                    : (m.senderType === 'Ai'
                      ? 'bg-gradient-to-br from-blue-600 to-cyan-600 text-white rounded-tr-sm'
                      : 'bg-[#0B1938] text-white rounded-tr-sm')">
                  <div class="text-[10px] font-semibold uppercase tracking-wider mb-1 opacity-75">
                    {{ m.senderType === 'Customer' ? detail.summary.customer.displayName : (m.senderType === 'Ai' ? '🤖 QareebAI (gpt-5-mini)' : '👤 Human Agent') }}
                  </div>
                  <div class="text-sm whitespace-pre-wrap leading-relaxed">{{ m.content }}</div>
                  @if (m.attachmentUrl) {
                    <img [src]="m.attachmentUrl" [alt]="m.content" class="mt-2 rounded-xl max-h-56 w-auto object-cover border border-white/20" />
                  }
                  <div class="text-[10px] mt-1 opacity-70 text-right">{{ m.createdAt | date:'shortTime' }} · {{ m.deliveryStatus }}</div>
                </div>
              </div>
            }
          </div>

          <!-- AI Suggested Draft Banner -->
          @if (aiSuggestion()) {
            <div class="mx-4 sm:mx-6 mb-2 p-3 rounded-xl bg-blue-50 border border-blue-200 flex items-start justify-between gap-3">
              <div class="text-xs text-blue-950">
                <div class="font-bold mb-0.5">✨ AI Suggested Reply (gpt-5-mini)</div>
                <p>{{ aiSuggestion() }}</p>
              </div>
              <div class="flex gap-1.5 shrink-0">
                <button (click)="useSuggestion()" class="px-2.5 py-1 rounded-lg bg-blue-600 text-white text-xs font-semibold cursor-pointer">Use</button>
                <button (click)="aiSuggestion.set(null)" class="px-2 py-1 rounded-lg bg-white text-slate-600 text-xs cursor-pointer">✕</button>
              </div>
            </div>
          }

          <!-- Composer -->
          <div class="p-3 sm:p-4 bg-white border-t border-slate-200">
            <div class="flex items-center gap-2 mb-2 overflow-x-auto pb-1">
              <button
                (click)="requestAiSuggestion()"
                [disabled]="suggestLoading()"
                class="shrink-0 text-xs px-2.5 py-1 rounded-lg bg-blue-50 hover:bg-blue-100 text-blue-700 font-semibold cursor-pointer disabled:opacity-50">
                {{ suggestLoading() ? 'Thinking...' : '✨ Suggest AI Reply' }}
              </button>
              @for (canned of cannedReplies; track canned) {
                <button (click)="replyText = canned" class="shrink-0 text-xs px-2.5 py-1 rounded-lg bg-slate-100 hover:bg-slate-200 text-slate-600 cursor-pointer truncate max-w-44">
                  {{ canned }}
                </button>
              }
            </div>
            <form (ngSubmit)="sendReply()" class="flex gap-2">
              <input
                [(ngModel)]="replyText"
                name="replyText"
                placeholder="Type a reply (sending switches to Human Handling)..."
                class="flex-1 min-w-0 rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
              <button
                type="submit"
                [disabled]="!replyText.trim()"
                class="shrink-0 px-4 sm:px-5 py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold disabled:opacity-40 cursor-pointer">
                Send
              </button>
            </form>
          </div>
        } @else {
          <div class="flex-1 flex items-center justify-center text-slate-400 text-sm p-6 text-center">
            Select a conversation from the left panel
          </div>
        }
      </div>

      <!-- RIGHT PANEL: Customer Profile, Internal Notes & Orders -->
      @if (selected(); as detail) {
        <div
          class="w-full lg:w-80 shrink-0 border-l border-slate-200 bg-white overflow-y-auto p-5 space-y-6"
          [class]="mobilePanel() === 'info' ? 'block' : 'hidden lg:block'">
          <div class="lg:hidden flex items-center justify-between pb-3 border-b border-slate-200">
            <button
              type="button"
              (click)="mobilePanel.set('chat')"
              class="px-3 py-1.5 rounded-lg bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-semibold cursor-pointer">
              ← Back to Chat
            </button>
            <span class="text-xs font-semibold text-slate-500">Customer Details</span>
          </div>

          <div>
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-400">Customer Profile</h3>
            <div class="mt-3 flex items-center gap-3">
              <div class="h-11 w-11 rounded-full bg-blue-100 text-blue-800 font-bold flex items-center justify-center shrink-0">
                {{ detail.summary.customer.displayName.charAt(0).toUpperCase() }}
              </div>
              <div class="min-w-0">
                <div class="font-bold text-slate-900 truncate">{{ detail.summary.customer.displayName }}</div>
                <div class="text-xs text-slate-500">{{ detail.summary.customer.phoneNumber || 'No phone captured yet' }}</div>
              </div>
            </div>
            @if (detail.summary.customer.district) {
              <div class="mt-2 text-xs text-slate-600">
                📍 {{ detail.summary.customer.area }}, {{ detail.summary.customer.district }}
              </div>
            }
            @if (detail.summary.customer.labels.length > 0) {
              <div class="mt-2.5 flex flex-wrap gap-1.5">
                @for (lbl of detail.summary.customer.labels; track lbl) {
                  <span class="px-2 py-0.5 rounded-full bg-slate-100 text-slate-700 text-[11px] font-medium">{{ lbl }}</span>
                }
              </div>
            }
          </div>

          <!-- Internal Notes -->
          <div class="pt-4 border-t border-slate-200">
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-400 mb-2">Internal Notes (Private)</h3>
            <div class="space-y-2 mb-3 max-h-40 overflow-y-auto">
              @for (n of detail.notes; track n.id) {
                <div class="p-2.5 rounded-xl bg-amber-50 border border-amber-200/70 text-xs">
                  <div class="font-semibold text-amber-900">{{ n.authorName }}</div>
                  <div class="text-amber-800 mt-0.5">{{ n.note }}</div>
                </div>
              } @empty {
                <div class="text-xs text-slate-400">No internal notes yet.</div>
              }
            </div>
            <form (ngSubmit)="addNote()" class="flex gap-1.5">
              <input [(ngModel)]="noteText" name="noteText" placeholder="Add private agent note..."
                class="flex-1 min-w-0 rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs outline-none focus:ring-2 focus:ring-amber-400" />
              <button type="submit" class="px-2.5 py-1.5 rounded-lg bg-amber-500 hover:bg-amber-600 text-white text-xs font-semibold cursor-pointer">
                Add
              </button>
            </form>
          </div>

          <!-- Recent Orders -->
          <div class="pt-4 border-t border-slate-200">
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-400 mb-2">Recent Orders</h3>
            <div class="space-y-2">
              @for (o of detail.recentOrders; track o.id) {
                <div class="p-3 rounded-xl border border-slate-200 bg-slate-50 text-xs">
                  <div class="flex justify-between font-bold text-slate-800">
                    <span>{{ o.orderNumber }}</span>
                    <span class="text-blue-700">৳{{ o.totalAmount | number:'1.0-0' }}</span>
                  </div>
                  <div class="text-slate-500 mt-1">{{ o.status }} · {{ o.paymentMethod }}</div>
                </div>
              } @empty {
                <div class="text-xs text-slate-400">No orders from this customer yet.</div>
              }
            </div>
          </div>
        </div>
      }
    </div>

    <!-- Simulate Incoming Messenger Webhook Modal -->
    @if (showSimulator()) {
      <div class="fixed inset-0 bg-slate-950/50 flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
          <div class="flex items-center justify-between">
            <h2 class="font-bold text-slate-900">Simulate Messenger Webhook Event</h2>
            <button (click)="showSimulator.set(false)" class="text-slate-400 hover:text-slate-700 cursor-pointer">✕</button>
          </div>
          <p class="text-xs text-slate-500">
            Sends a live Messenger webhook through the backend pipeline, triggers Azure <code>gpt-5-mini</code> tool calls against your PostgreSQL catalog, and updates this Inbox via SignalR.
          </p>
          <div class="space-y-3">
            <div>
              <label class="text-xs font-semibold text-slate-700">Connected Facebook Page</label>
              <select [(ngModel)]="simChannelId" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm">
                @for (ch of channels(); track ch.id) {
                  <option [value]="ch.id">{{ ch.accountName }} ({{ ch.connectionStatus }})</option>
                }
              </select>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Customer Name</label>
              <input [(ngModel)]="simSenderName" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Customer Message (Bangla / English)</label>
              <textarea [(ngModel)]="simMessage" rows="3" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"></textarea>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <button (click)="showSimulator.set(false)" class="px-4 py-2 rounded-lg text-sm text-slate-600 hover:bg-slate-100 cursor-pointer">Cancel</button>
            <button (click)="runSimulation()" [disabled]="simSending()"
              class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold disabled:opacity-50 cursor-pointer">
              {{ simSending() ? 'Processing...' : 'Send & Trigger AI' }}
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class InboxComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly hub = inject(InboxHubService);
  readonly tour = inject(GuidedTourService);
  private subs = new Subscription();

  conversations = signal<ConversationListItem[]>([]);
  selected = signal<ConversationDetail | null>(null);
  channels = signal<ConnectedChannel[]>([]);
  filterMode = signal('');
  mobilePanel = signal<'list' | 'chat' | 'info'>('list');
  aiSuggestion = signal<string | null>(null);
  suggestLoading = signal(false);

  showSimulator = signal(false);
  simSending = signal(false);
  simChannelId = '';
  simSenderName = 'Nusrat Jahan';
  simMessage = 'Apnader black color-er shirt ache? Dam koto?';

  searchQuery = '';
  replyText = '';
  noteText = '';
  cannedReplies = [
    'জি স্যার, ঢাকায় ডেলিভারি চার্জ ৳৭০ এবং ঢাকার বাইরে ৳১৩০।',
    'অর্ডার কনফার্ম করতে আপনার নাম, ফোন নম্বর ও ঠিকানা দিন।'
  ];

  ngOnInit(): void {
    this.loadConversations();
    this.api.getChannels().subscribe((chs) => {
      this.channels.set(chs);
      if (chs.length > 0) this.simChannelId = chs[0].id;
    });

    this.subs.add(this.hub.messageReceived$.subscribe(() => this.refreshActiveAndList()));
    this.subs.add(this.hub.messageSent$.subscribe(() => this.refreshActiveAndList()));
    this.subs.add(this.hub.aiStatusChanged$.subscribe(() => this.refreshActiveAndList()));
    this.tour.autoStartPageTour('inbox');
  }

  ngOnDestroy(): void {
    this.subs.unsubscribe();
  }

  loadConversations() {
    this.api.getConversations(this.searchQuery, undefined, this.filterMode()).subscribe((list) => {
      this.conversations.set(list);
      if (!this.selected() && list.length > 0) {
        this.selectConversation(list[0].id);
      }
    });
  }

  openConversation(id: string) {
    this.selectConversation(id);
    this.mobilePanel.set('chat');
  }

  selectConversation(id: string) {
    this.aiSuggestion.set(null);
    this.api.getConversationDetail(id).subscribe((detail) => this.selected.set(detail));
  }

  refreshActiveAndList() {
    this.loadConversations();
    const curId = this.selected()?.summary.id;
    if (curId) this.selectConversation(curId);
  }

  sendReply() {
    const id = this.selected()?.summary.id;
    if (!id || !this.replyText.trim()) return;
    const text = this.replyText.trim();
    this.replyText = '';
    this.api.sendMessage(id, text).subscribe(() => this.refreshActiveAndList());
  }

  pauseAi() {
    const id = this.selected()?.summary.id;
    if (!id) return;
    this.api.pauseAi(id).subscribe(() => this.refreshActiveAndList());
  }

  resumeAi() {
    const id = this.selected()?.summary.id;
    if (!id) return;
    this.api.resumeAi(id).subscribe(() => this.refreshActiveAndList());
  }

  changeStatus(status: string) {
    const id = this.selected()?.summary.id;
    if (!id) return;
    this.api.updateConversationStatus(id, status).subscribe(() => this.refreshActiveAndList());
  }

  addNote() {
    const id = this.selected()?.summary.id;
    if (!id || !this.noteText.trim()) return;
    const text = this.noteText.trim();
    this.noteText = '';
    this.api.addNote(id, text).subscribe(() => this.selectConversation(id));
  }

  requestAiSuggestion() {
    const id = this.selected()?.summary.id;
    if (!id) return;
    this.suggestLoading.set(true);
    this.api.getAiSuggestion(id).subscribe({
      next: (res) => {
        this.aiSuggestion.set(res.reply);
        this.suggestLoading.set(false);
      },
      error: () => this.suggestLoading.set(false)
    });
  }

  useSuggestion() {
    const s = this.aiSuggestion();
    if (s) {
      this.replyText = s;
      this.aiSuggestion.set(null);
    }
  }

  runSimulation() {
    if (!this.simChannelId || !this.simMessage.trim()) return;
    this.simSending.set(true);
    this.api.simulateIncomingMessage({
      connectedChannelId: this.simChannelId,
      senderExternalId: 'psid_' + this.simSenderName.toLowerCase().replace(/\s+/g, '_'),
      senderName: this.simSenderName,
      messageText: this.simMessage.trim()
    }).subscribe({
      next: () => {
        this.simSending.set(false);
        this.showSimulator.set(false);
        this.refreshActiveAndList();
      },
      error: () => this.simSending.set(false)
    });
  }
}
