import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { Product } from '../../core/models/api.models';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [FormsModule, DecimalPipe],
  template: `
    <div class="p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 class="text-2xl font-bold text-slate-900">Products & Live Inventory</h1>
          <p class="text-sm text-slate-500">Real-time variant stock & product images synced directly to your AI Sales Assistant</p>
        </div>
        <div class="flex gap-2">
          <button (click)="showCsvModal.set(true)" class="px-4 py-2 rounded-lg bg-white hover:bg-slate-50 border border-slate-200 text-slate-700 text-sm font-semibold cursor-pointer">
            ↑ Import CSV
          </button>
          <button (click)="openCreate()" class="px-4 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold cursor-pointer">
            + Add Product
          </button>
        </div>
      </div>

      <div class="bg-white rounded-xl border border-slate-200 overflow-hidden shadow-xs">
        <div class="p-4 border-b border-slate-200">
          <input [(ngModel)]="search" (ngModelChange)="loadProducts()" placeholder="Search by product name, SKU, size, or color..."
            class="w-full max-w-md rounded-lg border border-slate-200 px-3.5 py-2 text-sm outline-none focus:ring-2 focus:ring-emerald-500" />
        </div>

        <div class="divide-y divide-slate-200">
          @for (p of products(); track p.id) {
            <div class="p-5 hover:bg-slate-50/70 transition-colors">
              <div class="flex flex-wrap items-start justify-between gap-4">
                <div class="flex items-start gap-4">
                  @if (p.imageUrl) {
                    <img [src]="p.imageUrl" [alt]="p.name" class="h-16 w-16 rounded-xl object-cover border border-slate-200 shrink-0 bg-slate-100" />
                  } @else {
                    <div class="h-16 w-16 rounded-xl bg-slate-100 border border-slate-200 flex items-center justify-center text-slate-400 text-xs shrink-0">
                      No Img
                    </div>
                  }
                  <div>
                    <div class="flex items-center gap-2.5 flex-wrap">
                      <h3 class="font-bold text-slate-900">{{ p.name }}</h3>
                      <span class="text-xs font-mono px-2 py-0.5 rounded bg-slate-100 text-slate-600">{{ p.sku }}</span>
                      @if (p.categoryName) {
                        <span class="text-xs px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700">{{ p.categoryName }}</span>
                      }
                    </div>
                    <p class="text-xs text-slate-500 mt-1">{{ p.description }}</p>
                  </div>
                </div>

                <div class="flex items-start gap-4">
                  <div class="text-right">
                    @if (p.discountPrice) {
                      <span class="text-xs line-through text-slate-400 mr-1.5">৳{{ p.price | number:'1.0-0' }}</span>
                      <span class="text-lg font-bold text-emerald-700">৳{{ p.discountPrice | number:'1.0-0' }}</span>
                    } @else {
                      <span class="text-lg font-bold text-slate-900">৳{{ p.price | number:'1.0-0' }}</span>
                    }
                    <div class="text-xs text-slate-500">Total Stock: <strong>{{ p.totalAvailableStock }}</strong></div>
                  </div>
                  <button (click)="openEdit(p)" class="px-2.5 py-1.5 rounded-lg border border-slate-200 hover:bg-slate-100 text-xs font-semibold text-slate-700 cursor-pointer">
                    Edit / Image
                  </button>
                </div>
              </div>

              <!-- Variant Inventory Matrix -->
              <div class="mt-3 flex flex-wrap gap-2">
                @for (v of p.variants; track v.id) {
                  <div class="flex items-center gap-2 px-3 py-1.5 rounded-lg border text-xs"
                    [class]="v.isLowStock ? 'bg-amber-50 border-amber-200' : 'bg-white border-slate-200'">
                    <span class="font-mono text-slate-600">{{ v.sku }}</span>
                    @if (v.size || v.color) {
                      <span class="text-slate-800 font-medium">{{ v.size }} {{ v.color }}</span>
                    }
                    <span class="font-bold" [class]="v.isLowStock ? 'text-amber-700' : 'text-emerald-700'">
                      Qty: {{ v.availableQuantity }}
                    </span>
                    <button (click)="adjustStock(v.id, -1)" class="px-1.5 py-0.5 rounded bg-slate-100 hover:bg-slate-200 font-bold cursor-pointer">-</button>
                    <button (click)="adjustStock(v.id, 5)" class="px-1.5 py-0.5 rounded bg-emerald-100 hover:bg-emerald-200 text-emerald-800 font-bold cursor-pointer">+5</button>
                  </div>
                }
              </div>
            </div>
          } @empty {
            <div class="p-10 text-center text-slate-400 text-sm">No products found. Add your first product or import via CSV.</div>
          }
        </div>
      </div>
    </div>

    <!-- Create / Edit Product Modal -->
    @if (showProductModal()) {
      <div class="fixed inset-0 bg-slate-950/50 flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl space-y-4 max-h-[92vh] overflow-y-auto">
          <h2 class="font-bold text-slate-900 text-lg">{{ editingId() ? 'Edit Product & Image' : 'Add New Product' }}</h2>
          <div class="grid grid-cols-2 gap-3">
            <div class="col-span-2">
              <label class="text-xs font-semibold text-slate-700">Product Name</label>
              <input [(ngModel)]="form.name" placeholder="e.g. Denim Jacket - Indigo" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">SKU</label>
              <input [(ngModel)]="form.sku" [disabled]="!!editingId()" placeholder="JKT-IND-01" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm disabled:bg-slate-100" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Price (BDT ৳)</label>
              <input [(ngModel)]="form.price" type="number" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Discount Price (Optional)</label>
              <input [(ngModel)]="form.discountPrice" type="number" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            </div>

            @if (!editingId()) {
              <div>
                <label class="text-xs font-semibold text-slate-700">Initial Stock</label>
                <input [(ngModel)]="form.stock" type="number" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Size</label>
                <input [(ngModel)]="form.size" placeholder="M / L / XL" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Color</label>
                <input [(ngModel)]="form.color" placeholder="Black / Blue" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
              </div>
            }

            <!-- Product Image Upload + URL -->
            <div class="col-span-2 space-y-2 pt-1">
              <label class="text-xs font-semibold text-slate-700 block">Product Image (Shown in AI & Messenger replies)</label>
              <div class="flex items-center gap-3">
                @if (form.imageUrl) {
                  <img [src]="form.imageUrl" alt="Preview" class="h-14 w-14 rounded-lg object-cover border border-slate-200 shrink-0" />
                }
                <div class="flex-1 space-y-1.5">
                  <input type="file" accept="image/*" (change)="onFileSelected($event)"
                    class="block w-full text-xs text-slate-600 file:mr-3 file:py-1.5 file:px-3 file:rounded-lg file:border-0 file:text-xs file:font-semibold file:bg-emerald-50 file:text-emerald-700 hover:file:bg-emerald-100 cursor-pointer" />
                  <input [(ngModel)]="form.imageUrl" placeholder="Or paste public HTTPS image URL..."
                    class="w-full rounded-lg border border-slate-300 px-3 py-1.5 text-xs" />
                </div>
              </div>
              @if (uploading()) {
                <div class="text-xs text-emerald-700">Uploading image...</div>
              }
            </div>

            <div class="col-span-2">
              <label class="text-xs font-semibold text-slate-700">Description</label>
              <textarea [(ngModel)]="form.description" rows="2" class="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"></textarea>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <button (click)="showProductModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Cancel</button>
            <button (click)="saveProduct()" [disabled]="uploading()" class="px-4 py-2 rounded-lg bg-emerald-600 text-white text-sm font-semibold disabled:opacity-50 cursor-pointer">
              {{ editingId() ? 'Save Changes' : 'Create Product' }}
            </button>
          </div>
        </div>
      </div>
    }

    <!-- CSV Import Modal -->
    @if (showCsvModal()) {
      <div class="fixed inset-0 bg-slate-950/50 flex items-center justify-center p-4 z-50">
        <div class="bg-white rounded-2xl max-w-xl w-full p-6 shadow-2xl space-y-4">
          <div class="flex items-center justify-between">
            <h2 class="font-bold text-slate-900">Bulk CSV Inventory Import (200+ Products)</h2>
            <button (click)="downloadSampleCsv()" class="text-xs px-2.5 py-1 rounded-lg bg-slate-100 hover:bg-slate-200 text-slate-700 font-semibold cursor-pointer">
              ↓ Sample CSV
            </button>
          </div>
          <p class="text-xs text-slate-500">
            Columns: <code>Name,SKU,Price,DiscountPrice,Size,Color,Stock,Description,ImageUrl</code>
          </p>
          <input type="file" accept=".csv,text/csv" (change)="onCsvFileSelected($event)"
            class="block w-full text-xs text-slate-600 file:mr-3 file:py-1.5 file:px-3 file:rounded-lg file:border-0 file:text-xs file:font-semibold file:bg-emerald-50 file:text-emerald-700 hover:file:bg-emerald-100 cursor-pointer" />
          <textarea [(ngModel)]="csvText" rows="6" class="w-full rounded-lg border border-slate-300 px-3 py-2 text-xs font-mono"></textarea>
          @if (csvMessage()) {
            <div class="text-xs p-2.5 rounded-lg bg-emerald-50 text-emerald-800">{{ csvMessage() }}</div>
          }
          <div class="flex justify-end gap-2">
            <button (click)="showCsvModal.set(false)" class="px-4 py-2 text-sm text-slate-600 cursor-pointer">Close</button>
            <button (click)="importCsv()" class="px-4 py-2 rounded-lg bg-emerald-600 text-white text-sm font-semibold cursor-pointer">Import Now</button>
          </div>
        </div>
      </div>
    }
  `
})
export class ProductsComponent implements OnInit {
  private readonly api = inject(ApiService);

  products = signal<Product[]>([]);
  search = '';
  showProductModal = signal(false);
  editingId = signal<string | null>(null);
  showCsvModal = signal(false);
  uploading = signal(false);
  csvMessage = signal<string | null>(null);

  form = {
    name: '',
    sku: '',
    price: 1250,
    discountPrice: null as number | null,
    size: 'L',
    color: 'Black',
    stock: 20,
    imageUrl: '',
    description: ''
  };
  csvText = 'Name,SKU,Price,DiscountPrice,Size,Color,Stock,Description,ImageUrl\nPolo T-Shirt,POLO-001,750,650,M,White,15,100% Cotton Pique Polo,https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=600\nPolo T-Shirt,POLO-001,750,650,L,White,12,100% Cotton Pique Polo,https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=600';

  ngOnInit(): void {
    this.loadProducts();
  }

  loadProducts() {
    this.api.getProducts(this.search).subscribe((list) => this.products.set(list));
  }

  openCreate() {
    this.editingId.set(null);
    this.form = { name: '', sku: '', price: 1250, discountPrice: null, size: 'L', color: 'Black', stock: 20, imageUrl: '', description: '' };
    this.showProductModal.set(true);
  }

  openEdit(p: Product) {
    this.editingId.set(p.id);
    this.form = {
      name: p.name,
      sku: p.sku,
      price: p.price,
      discountPrice: p.discountPrice ?? null,
      size: '',
      color: '',
      stock: 0,
      imageUrl: p.imageUrl ?? '',
      description: p.description
    };
    this.showProductModal.set(true);
  }

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.uploading.set(true);
    this.api.uploadProductImage(file).subscribe({
      next: (res) => {
        this.form.imageUrl = res.imageUrl;
        this.uploading.set(false);
      },
      error: () => this.uploading.set(false)
    });
  }

  adjustStock(variantId: string, delta: number) {
    this.api.adjustInventory({
      productVariantId: variantId,
      quantityDelta: delta,
      transactionType: delta > 0 ? 'Restock' : 'Adjustment',
      notes: 'Quick stock adjustment from dashboard'
    }).subscribe(() => this.loadProducts());
  }

  saveProduct() {
    if (!this.form.name.trim() || !this.form.sku.trim()) return;
    const id = this.editingId();
    if (id) {
      this.api.updateProduct(id, {
        name: this.form.name,
        description: this.form.description,
        sku: this.form.sku,
        price: Number(this.form.price),
        discountPrice: this.form.discountPrice ? Number(this.form.discountPrice) : null,
        imageUrl: this.form.imageUrl || null,
        isActive: true
      }).subscribe(() => {
        this.showProductModal.set(false);
        this.loadProducts();
      });
    } else {
      this.api.createProduct({
        name: this.form.name,
        description: this.form.description,
        sku: this.form.sku,
        price: Number(this.form.price),
        discountPrice: this.form.discountPrice ? Number(this.form.discountPrice) : null,
        imageUrl: this.form.imageUrl || null,
        isActive: true,
        variants: [{
          sku: `${this.form.sku}-${this.form.size || 'STD'}`.toUpperCase(),
          size: this.form.size,
          color: this.form.color,
          initialStock: Number(this.form.stock),
          lowStockThreshold: 5
        }]
      }).subscribe(() => {
        this.showProductModal.set(false);
        this.loadProducts();
      });
    }
  }

  onCsvFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        this.csvText = reader.result;
      }
    };
    reader.readAsText(file);
  }

  downloadSampleCsv() {
    const blob = new Blob([this.csvText], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'bizpilot-products-sample.csv';
    a.click();
    URL.revokeObjectURL(url);
  }

  importCsv() {
    this.api.importProductsCsv(this.csvText).subscribe((res) => {
      this.csvMessage.set(`Imported ${res.importedProducts} product(s) and ${res.importedVariants} variant(s). Errors: ${res.errors.length}`);
      this.loadProducts();
    });
  }
}
