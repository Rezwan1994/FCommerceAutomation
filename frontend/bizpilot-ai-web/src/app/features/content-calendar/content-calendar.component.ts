import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { ConnectedChannel, ContentPost } from '../../core/models/api.models';

@Component({
  selector: 'app-content-calendar',
  standalone: true,
  imports: [FormsModule, DatePipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div>
        <h1 class="text-xl sm:text-2xl font-bold text-slate-900">Content Calendar & Publishing</h1>
        <p class="text-xs sm:text-sm text-slate-500">Draft → Approval Workflow → Scheduled & Published Facebook Posts</p>
      </div>

      <div class="grid grid-cols-1 md:grid-cols-2 gap-5">
        @for (p of posts(); track p.id) {
          <div class="bg-white rounded-2xl border border-slate-200/80 p-5 shadow-xs flex flex-col justify-between space-y-4">
            <div class="space-y-2.5">
              <div class="flex items-start justify-between gap-2">
                <div class="min-w-0">
                  <h3 class="font-bold text-slate-900 truncate">{{ p.title }}</h3>
                  <div class="text-xs text-slate-500">{{ p.platform }} · Created {{ p.createdAt | date:'mediumDate' }}</div>
                </div>
                <span class="shrink-0 px-2.5 py-0.5 rounded-full text-xs font-semibold" [class]="statusClass(p.status)">
                  {{ p.status }}
                </span>
              </div>

              @if (p.headline) {
                <div class="text-sm font-semibold text-blue-800">{{ p.headline }}</div>
              }
              <p class="text-sm text-slate-700 whitespace-pre-wrap">{{ p.caption }}</p>

              @if (p.hashtags.length > 0) {
                <div class="flex flex-wrap gap-1">
                  @for (tag of p.hashtags; track tag) {
                    <span class="text-[11px] px-2 py-0.5 rounded bg-slate-100 text-slate-600">{{ tag }}</span>
                  }
                </div>
              }

              @if (p.externalPostId) {
                <div class="text-xs text-blue-700 font-mono break-all">Published Post ID: {{ p.externalPostId }}</div>
              }
              @if (p.lastError) {
                <div class="text-xs text-rose-700 bg-rose-50 p-2 rounded-lg">{{ p.lastError }}</div>
              }
            </div>

            <!-- Workflow Actions -->
            <div class="pt-3 border-t border-slate-100 flex flex-wrap items-center gap-2">
              @if (p.status === 'Draft') {
                <button (click)="submitApproval(p.id)" class="px-3 py-1.5 rounded-lg bg-amber-500 hover:bg-amber-600 text-white text-xs font-semibold cursor-pointer transition">
                  Submit for Approval
                </button>
              }
              @if (p.status === 'PendingApproval') {
                <button (click)="approve(p.id, true)" class="px-3 py-1.5 rounded-lg bg-blue-600 hover:bg-blue-700 text-white text-xs font-semibold cursor-pointer transition">
                  ✓ Approve Post
                </button>
                <button (click)="approve(p.id, false)" class="px-3 py-1.5 rounded-lg bg-slate-200 hover:bg-slate-300 text-slate-700 text-xs font-semibold cursor-pointer transition">
                  Request Changes
                </button>
              }
              @if (p.status === 'Approved') {
                <button (click)="publishNow(p.id)" [disabled]="channels().length === 0"
                  class="px-3 py-1.5 rounded-lg bg-[#0B1938] hover:bg-blue-900 text-white text-xs font-semibold disabled:opacity-40 cursor-pointer transition">
                  🚀 Publish Now to FB Page
                </button>
              }
              @if (p.status === 'Failed') {
                <button (click)="retry(p.id)" class="px-3 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold cursor-pointer transition">
                  ↻ Retry Publishing
                </button>
              }
              @if (p.status === 'Scheduled') {
                <button (click)="cancel(p.id)" class="px-3 py-1.5 rounded-lg bg-slate-200 text-slate-700 text-xs font-semibold cursor-pointer transition">
                  Cancel Schedule
                </button>
              }
            </div>
          </div>
        } @empty {
          <div class="md:col-span-2 p-10 text-center bg-white rounded-2xl border border-slate-200 text-slate-400 text-sm">
            No marketing posts yet. Generate your first post in the AI Marketing Studio!
          </div>
        }
      </div>
    </div>
  `
})
export class ContentCalendarComponent implements OnInit {
  private readonly api = inject(ApiService);
  posts = signal<ContentPost[]>([]);
  channels = signal<ConnectedChannel[]>([]);

  ngOnInit(): void {
    this.load();
    this.api.getChannels().subscribe((c) => this.channels.set(c.filter((x) => x.connectionStatus === 'Connected')));
  }

  load() {
    this.api.getContentPosts().subscribe((list) => this.posts.set(list));
  }

  submitApproval(id: string) {
    this.api.submitPostForApproval(id).subscribe(() => this.load());
  }

  approve(id: string, ok: boolean) {
    this.api.approvePost(id, ok).subscribe(() => this.load());
  }

  publishNow(id: string) {
    const ch = this.channels()[0];
    if (!ch) return;
    this.api.schedulePost(id, ch.id, new Date().toISOString()).subscribe(() => this.load());
  }

  retry(id: string) {
    this.api.retryPost(id).subscribe(() => this.load());
  }

  cancel(id: string) {
    this.api.cancelPost(id).subscribe(() => this.load());
  }

  statusClass(status: string): string {
    switch (status) {
      case 'Published': return 'bg-blue-100 text-blue-800';
      case 'Approved': return 'bg-cyan-100 text-cyan-800';
      case 'PendingApproval': return 'bg-amber-100 text-amber-800';
      case 'Scheduled': return 'bg-indigo-100 text-indigo-800';
      case 'Failed': return 'bg-rose-100 text-rose-800';
      default: return 'bg-slate-100 text-slate-700';
    }
  }
}
