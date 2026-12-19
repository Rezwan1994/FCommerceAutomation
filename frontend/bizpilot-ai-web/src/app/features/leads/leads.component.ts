import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { Lead, Product } from '../../core/models/api.models';

@Component({
  selector: 'app-leads',
  standalone: true,
  imports: [FormsModule, DatePipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">Leads CRM</h1>
          <p class="text-sm text-slate-500">Track prospective F-commerce buyers captured from Messenger and AI conversations</p>
        </div>
        <button (click)="showModal.set(true)" class="self-start sm:self-auto px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer">
          + New Lead
        </button>
      </div>

      <div class="bg-white rounded-2xl border border-slate-200/80 overflow-x-auto shadow-xs">
        <table class="w-full min-w-[680px] text-sm text-left">
          <thead class="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
            <tr>
              <th class="px-5 py-3.5">Customer</th>
              <th class="px-5 py-3.5">Phone (BD)</th>
              <th class="px-5 py-3.5">Interested Product</th>
              <th class="px-5 py-3.5">Source</th>
              <th class="px-5 py-3.5">Status</th>
              <th class="px-5 py-3.5">Created</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-200">
            @for (l of leads(); track l.id) {
              <tr class="hover:bg-slate-50/70">
                <td class="px-5 py-3.5">
                  <div class="font-semibold text-slate-900">{{ l.customerName }}</div>
                  @if (l.notes) { <div class="text-xs text-slate-500">{{ l.notes }}</div> }
                </td>
                <td class="px-5 py-3.5 font-mono text-xs text-slate-700">{{ l.customerPhone || '—' }}</td>
                <td class="px-5 py-3.5 text-slate-700">{{ l.interestedProductName || 'General Inquiry' }}</td>
                <td class="px-5 py-3.5 text-xs text-slate-500">{{ l.leadSource }}</td>
                <td class="px-5 py-3.5">
                  <select [ngModel]="l.status" (ngModelChange)="updateStatus(l.id, $event)"
                    class="rounded-lg border border-slate-200 px-2.5 py-1 text-xs font-semibold bg-white">
                    <option value="New">New</option>
                    <option value="Contacted">Contacted</option>
                    <option value="Interested">Interested</option>
                    <option value="Converted">Converted</option>
                    <option value="Lost">Lost</option>
                  </select>
                </td>
                <td class="px-5 py-3.5 text-xs text-slate-500">{{ l.createdAt | date:'mediumDate' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="p-8 text-center text-slate-400">No leads captured yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>

    @if (showModal()) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-[1px] flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-md w-full p-5 sm:p-6 shadow-2xl space-y-4">
          <h2 class="font-bold text-slate-900">Create Sales Lead</h2>
          <div class="space-y-3">
            <input [(ngModel)]="form.customerName" placeholder="Customer Name" class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            <input [(ngModel)]="form.phoneNumber" placeholder="BD Mobile (e.g. 01712345678)" class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            <select [(ngModel)]="form.interestedProductId" class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
              <option value="">Select Interested Product (Optional)</option>
              @for (p of products(); track p.id) {
                <option [value]="p.id">{{ p.name }} (৳{{ p.price }})</option>
              }
            </select>
            <textarea [(ngModel)]="form.notes" rows="2" placeholder="Notes..." class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"></textarea>
          </div>
          <div class="flex justify-end gap-2">
            <button (click)="showModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button (click)="create()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 text-white text-sm font-semibold cursor-pointer">Save Lead</button>
          </div>
        </div>
      </div>
    }
  `
})
export class LeadsComponent implements OnInit {
  private readonly api = inject(ApiService);
  leads = signal<Lead[]>([]);
  products = signal<Product[]>([]);
  showModal = signal(false);

  form = { customerName: '', phoneNumber: '', interestedProductId: '', notes: '' };

  ngOnInit(): void {
    this.load();
    this.api.getProducts().subscribe((p) => this.products.set(p));
  }

  load() {
    this.api.getLeads().subscribe((list) => this.leads.set(list));
  }

  updateStatus(id: string, status: string) {
    this.api.updateLeadStatus(id, status).subscribe(() => this.load());
  }

  create() {
    if (!this.form.customerName.trim()) return;
    this.api.createLead({
      customerName: this.form.customerName,
      phoneNumber: this.form.phoneNumber,
      leadSource: 'FacebookMessenger',
      interestedProductId: this.form.interestedProductId || null,
      notes: this.form.notes
    }).subscribe(() => {
      this.showModal.set(false);
      this.form = { customerName: '', phoneNumber: '', interestedProductId: '', notes: '' };
      this.load();
    });
  }
}
