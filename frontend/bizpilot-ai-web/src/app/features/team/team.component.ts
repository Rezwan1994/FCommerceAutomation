import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { WorkspaceMember } from '../../core/models/api.models';

@Component({
  selector: 'app-team',
  standalone: true,
  imports: [FormsModule, DatePipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-5xl mx-auto space-y-6">
      <div>
        <h1 class="text-xl sm:text-2xl font-bold text-slate-900">Team & Role-Based Access Control (RBAC)</h1>
        <p class="text-xs sm:text-sm text-slate-500">Invite Sales Agents, Support Agents, Business Admins, and Marketing Managers</p>
      </div>

      <!-- Invite Form -->
      <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 space-y-3">
        <h2 class="font-bold text-slate-900 text-sm">Invite Team Member</h2>
        @if (error()) {
          <div class="text-xs text-rose-700 bg-rose-50 border border-rose-200 p-2.5 rounded-xl">{{ error() }}</div>
        }
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <input [(ngModel)]="invite.fullName" placeholder="Full Name" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
          <input [(ngModel)]="invite.email" type="email" placeholder="agent@company.bd" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
          <select [(ngModel)]="invite.roleName" class="rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
            @for (r of roles; track r) {
              <option [value]="r">{{ r }}</option>
            }
          </select>
          <button (click)="inviteMember()" class="rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold px-4 py-2 shadow-xs cursor-pointer transition">
            + Invite Member
          </button>
        </div>
      </div>

      <!-- Members Table -->
      <div class="bg-white rounded-2xl border border-slate-200/80 overflow-hidden shadow-xs">
        <div class="overflow-x-auto">
          <table class="w-full min-w-[600px] text-sm text-left">
            <thead class="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
              <tr>
                <th class="px-5 py-3.5">Member</th>
                <th class="px-5 py-3.5">Role</th>
                <th class="px-5 py-3.5">Status</th>
                <th class="px-5 py-3.5">Joined</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-200">
              @for (m of members(); track m.memberId) {
                <tr class="hover:bg-slate-50/70 transition">
                  <td class="px-5 py-3.5">
                    <div class="font-semibold text-slate-900">{{ m.fullName }}</div>
                    <div class="text-xs text-slate-500">{{ m.email }}</div>
                  </td>
                  <td class="px-5 py-3.5">
                    <select [ngModel]="m.roleName" (ngModelChange)="changeRole(m.memberId, $event)"
                      class="rounded-lg border border-slate-200 px-2.5 py-1 text-xs font-semibold bg-white focus:outline-none focus:ring-2 focus:ring-blue-500/30">
                      @for (r of roles; track r) {
                        <option [value]="r">{{ r }}</option>
                      }
                    </select>
                  </td>
                  <td class="px-5 py-3.5">
                    <span class="px-2.5 py-0.5 rounded-full bg-blue-50 text-blue-700 text-xs font-semibold">{{ m.status }}</span>
                  </td>
                  <td class="px-5 py-3.5 text-xs text-slate-500">{{ m.joinedAt | date:'mediumDate' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `
})
export class TeamComponent implements OnInit {
  private readonly api = inject(ApiService);
  members = signal<WorkspaceMember[]>([]);
  error = signal<string | null>(null);

  roles = ['BusinessOwner', 'BusinessAdmin', 'SalesAgent', 'SupportAgent', 'MarketingManager'];
  invite = { fullName: '', email: '', roleName: 'SalesAgent' };

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.api.getMembers().subscribe((list) => this.members.set(list));
  }

  inviteMember() {
    this.error.set(null);
    if (!this.invite.email.trim() || !this.invite.fullName.trim()) return;
    this.api.inviteMember(this.invite).subscribe({
      next: () => {
        this.invite = { fullName: '', email: '', roleName: 'SalesAgent' };
        this.load();
      },
      error: (err) => this.error.set(err?.error?.message ?? 'Could not invite member.')
    });
  }

  changeRole(memberId: string, roleName: string) {
    this.api.updateMemberRole(memberId, roleName).subscribe(() => this.load());
  }
}
