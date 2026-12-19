import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { OrderDto, Product } from '../../core/models/api.models';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">Order Management (BDT)</h1>
          <p class="text-sm text-slate-500">Cash on Delivery, bKash/Nagad reference tracking & automatic inventory deduction</p>
        </div>
        <button (click)="showModal.set(true)" class="self-start sm:self-auto px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs cursor-pointer">
          + Create Order
        </button>
      </div>

      <div class="bg-white rounded-2xl border border-slate-200/80 overflow-x-auto shadow-xs">
        <table class="w-full min-w-[720px] text-sm text-left">
          <thead class="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
            <tr>
              <th class="px-5 py-3.5">Order #</th>
              <th class="px-5 py-3.5">Customer</th>
              <th class="px-5 py-3.5">Items</th>
              <th class="px-5 py-3.5">Payment</th>
              <th class="px-5 py-3.5">Total (BDT)</th>
              <th class="px-5 py-3.5">Status</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-200">
            @for (o of orders(); track o.id) {
              <tr class="hover:bg-slate-50/70">
                <td class="px-5 py-3.5">
                  <div class="font-mono font-bold text-slate-900">{{ o.orderNumber }}</div>
                  <div class="text-xs text-slate-400">{{ o.createdAt | date:'short' }}</div>
                </td>
                <td class="px-5 py-3.5">
                  <div class="font-semibold text-slate-900">{{ o.customerName }}</div>
                  <div class="text-xs text-slate-500 font-mono">{{ o.customerPhone }}</div>
                </td>
                <td class="px-5 py-3.5 text-xs text-slate-700">
                  @for (i of o.items; track i.id) {
                    <div>{{ i.quantity }}× {{ i.productNameSnapshot }}</div>
                  }
                </td>
                <td class="px-5 py-3.5 text-xs">
                  <span class="px-2 py-0.5 rounded-md bg-slate-100 font-semibold text-slate-700">{{ o.paymentMethod }}</span>
                  @if (o.paymentReference) {
                    <div class="font-mono text-[11px] text-blue-700 mt-0.5">Trx: {{ o.paymentReference }}</div>
                  }
                </td>
                <td class="px-5 py-3.5 font-bold text-blue-700">
                  ৳{{ o.totalAmount | number:'1.0-0' }}
                  <div class="text-[11px] font-normal text-slate-400">Delivery: ৳{{ o.deliveryCharge | number:'1.0-0' }}</div>
                </td>
                <td class="px-5 py-3.5">
                  <select [ngModel]="o.status" (ngModelChange)="updateStatus(o.id, $event)"
                    class="rounded-lg border border-slate-200 px-2.5 py-1 text-xs font-semibold bg-white">
                    <option value="Pending">Pending</option>
                    <option value="Confirmed">Confirmed</option>
                    <option value="Processing">Processing</option>
                    <option value="Shipped">Shipped</option>
                    <option value="Delivered">Delivered</option>
                    <option value="Cancelled">Cancelled</option>
                  </select>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="p-8 text-center text-slate-400">No orders created yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>

    @if (showModal()) {
      <div class="fixed inset-0 bg-slate-950/60 backdrop-blur-[1px] flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-lg w-full p-5 sm:p-6 shadow-2xl space-y-4 max-h-[92vh] overflow-y-auto">
          <h2 class="font-bold text-slate-900">Create Bangladesh Order</h2>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label class="text-xs font-semibold text-slate-700">Customer Name</label>
              <input [(ngModel)]="form.fullName" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">BD Mobile</label>
              <input [(ngModel)]="form.phoneNumber" placeholder="017XXXXXXXX" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">District</label>
              <select [(ngModel)]="form.district" (ngModelChange)="onDistrictChange()" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
                <option value="Dhaka">Dhaka (৳70 Delivery)</option>
                <option value="Chattogram">Chattogram (৳130)</option>
                <option value="Sylhet">Sylhet (৳130)</option>
                <option value="Rajshahi">Rajshahi (৳130)</option>
                <option value="Khulna">Khulna (৳130)</option>
              </select>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Area / Thana</label>
              <input [(ngModel)]="form.area" placeholder="Dhanmondi / Uttara" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            </div>
            <div class="sm:col-span-2">
              <label class="text-xs font-semibold text-slate-700">Address Line</label>
              <input [(ngModel)]="form.addressLine" placeholder="House, Road, Block" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            </div>
            <div class="sm:col-span-2">
              <label class="text-xs font-semibold text-slate-700">Product</label>
              <select [(ngModel)]="form.productId" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
                @for (p of products(); track p.id) {
                  <option [value]="p.id">{{ p.name }} — ৳{{ p.discountPrice || p.price }} (Stock: {{ p.totalAvailableStock }})</option>
                }
              </select>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Quantity</label>
              <input [(ngModel)]="form.quantity" type="number" min="1" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Payment Method</label>
              <select [(ngModel)]="form.paymentMethod" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none">
                <option value="Cod">Cash on Delivery (COD)</option>
                <option value="Bkash">bKash</option>
                <option value="Nagad">Nagad</option>
              </select>
            </div>
            @if (form.paymentMethod !== 'Cod') {
              <div class="sm:col-span-2">
                <label class="text-xs font-semibold text-slate-700">bKash / Nagad TrxID Reference</label>
                <input [(ngModel)]="form.paymentReference" placeholder="e.g. 9G8H7J6K5L" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none" />
              </div>
            }
          </div>
          @if (error()) {
            <div class="text-xs text-rose-700 bg-rose-50 p-2.5 rounded-xl">{{ error() }}</div>
          }
          <div class="flex justify-end gap-2 pt-2">
            <button (click)="showModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button (click)="create()" class="px-4 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 text-white text-sm font-semibold cursor-pointer">Confirm Order</button>
          </div>
        </div>
      </div>
    }
  `
})
export class OrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  orders = signal<OrderDto[]>([]);
  products = signal<Product[]>([]);
  showModal = signal(false);
  error = signal<string | null>(null);

  form = {
    fullName: '',
    phoneNumber: '',
    district: 'Dhaka',
    area: '',
    addressLine: '',
    productId: '',
    quantity: 1,
    deliveryCharge: 70,
    paymentMethod: 'Cod',
    paymentReference: ''
  };

  ngOnInit(): void {
    this.load();
    this.api.getProducts().subscribe((p) => {
      this.products.set(p);
      if (p.length > 0) this.form.productId = p[0].id;
    });
  }

  load() {
    this.api.getOrders().subscribe((list) => this.orders.set(list));
  }

  onDistrictChange() {
    this.form.deliveryCharge = this.form.district === 'Dhaka' ? 70 : 130;
  }

  updateStatus(id: string, status: string) {
    this.api.updateOrderStatus(id, status).subscribe(() => this.load());
  }

  create() {
    this.error.set(null);
    if (!this.form.productId || !this.form.fullName.trim()) return;
    this.api.createOrder({
      items: [{ productId: this.form.productId, quantity: Number(this.form.quantity) }],
      shippingAddress: {
        fullName: this.form.fullName,
        phoneNumber: this.form.phoneNumber,
        district: this.form.district,
        area: this.form.area,
        addressLine: this.form.addressLine
      },
      deliveryCharge: this.form.deliveryCharge,
      discountAmount: 0,
      paymentMethod: this.form.paymentMethod,
      paymentReference: this.form.paymentReference || null
    }).subscribe({
      next: () => {
        this.showModal.set(false);
        this.load();
      },
      error: (err) => this.error.set(err?.error?.message ?? 'Failed to create order')
    });
  }
}
