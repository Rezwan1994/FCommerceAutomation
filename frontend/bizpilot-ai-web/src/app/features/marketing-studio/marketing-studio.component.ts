import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { BrandProfile, GeneratedMarketingContent, Product } from '../../core/models/api.models';

@Component({
  selector: 'app-marketing-studio',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <div class="p-4 sm:p-6 lg:p-8 max-w-7xl mx-auto space-y-6">
      <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900">AI Marketing Studio</h1>
          <p class="text-xs sm:text-sm text-slate-500">Generate Bangla & English captions, hashtags, CTAs, and creative image prompts using Azure <code class="text-blue-700 font-semibold">gpt-5-mini</code></p>
        </div>
        <a routerLink="/content-calendar" class="self-start sm:self-auto px-4 py-2 rounded-xl bg-white hover:bg-slate-50 border border-slate-200 text-slate-700 text-sm font-semibold shadow-xs transition">
          View Content Calendar →
        </a>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <!-- Generator Input -->
        <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 sm:p-6 space-y-4">
          <h2 class="font-bold text-slate-900">Campaign Generator</h2>
          <div class="space-y-3">
            <div>
              <label class="text-xs font-semibold text-slate-700">Campaign Topic</label>
              <input [(ngModel)]="gen.topic" placeholder="e.g. Winter collection launch"
                class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Feature a Product (Optional)</label>
              <select [(ngModel)]="gen.productId" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
                <option value="">None (Brand-level campaign)</option>
                @for (p of products(); track p.id) {
                  <option [value]="p.id">{{ p.name }} (৳{{ p.discountPrice || p.price }})</option>
                }
              </select>
            </div>
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
              <div>
                <label class="text-xs font-semibold text-slate-700">Platform</label>
                <select [(ngModel)]="gen.platform" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
                  <option value="Facebook">Facebook</option>
                  <option value="Instagram">Instagram</option>
                </select>
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">Language</label>
                <select [(ngModel)]="gen.language" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500">
                  <option value="Both">Bangla & English</option>
                  <option value="Bangla">Bangla</option>
                  <option value="English">English</option>
                </select>
              </div>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Objective</label>
              <input [(ngModel)]="gen.campaignObjective" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <button (click)="generate()" [disabled]="generating() || !gen.topic.trim()"
              class="w-full py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white font-semibold text-sm shadow-xs disabled:opacity-50 cursor-pointer transition">
              {{ generating() ? 'Generating with gpt-5-mini...' : '✨ Generate AI Marketing Copy' }}
            </button>
          </div>
        </div>

        <!-- Generated Output Preview -->
        <div class="lg:col-span-2 bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 sm:p-6 space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <h2 class="font-bold text-slate-900">Generated Creative Output</h2>
            @if (draftSaved()) {
              <span class="text-xs font-semibold text-blue-700 bg-blue-50 border border-blue-200 px-3 py-1 rounded-full">Saved to Content Calendar!</span>
            }
          </div>

          @if (output(); as o) {
            <div class="space-y-4">
              <div class="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2">
                <div class="text-xs font-bold uppercase text-blue-700">Promotional Headline</div>
                <div class="font-bold text-slate-900 text-base sm:text-lg">{{ o.headline }}</div>
              </div>

              <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div class="p-4 rounded-xl bg-blue-50/60 border border-blue-200 space-y-1.5">
                  <div class="text-xs font-bold text-blue-800">বাংলা ক্যাপশন (Bangla)</div>
                  <p class="text-sm text-slate-800 whitespace-pre-wrap leading-relaxed">{{ o.banglaCaption }}</p>
                </div>
                <div class="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-1.5">
                  <div class="text-xs font-bold text-slate-700">English Caption</div>
                  <p class="text-sm text-slate-800 whitespace-pre-wrap leading-relaxed">{{ o.englishCaption }}</p>
                </div>
              </div>

              <div class="flex flex-wrap gap-1.5">
                @for (tag of o.hashtags; track tag) {
                  <span class="px-2.5 py-1 rounded-full bg-slate-100 text-slate-700 text-xs font-medium">{{ tag }}</span>
                }
              </div>

              <div class="p-3.5 rounded-xl bg-amber-50 border border-amber-200 text-xs text-amber-900">
                <strong>Image / Banner Concept Prompt:</strong> {{ o.imagePrompt }}
              </div>

              <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pt-2">
                <span class="text-xs text-slate-400">Generated by {{ o.provider }} / {{ o.model }}</span>
                <button (click)="saveAsDraft('bn')" class="px-5 py-2.5 rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-sm font-semibold cursor-pointer transition">
                  Save Bangla Draft to Calendar
                </button>
              </div>
            </div>
          } @else {
            <div class="py-12 sm:py-16 text-center text-slate-400 text-sm">
              Enter a campaign topic and click <strong>Generate AI Marketing Copy</strong> to create tailored Bangla & English Facebook posts.
            </div>
          }
        </div>
      </div>

      <!-- Brand Profile Settings -->
      @if (brand(); as b) {
        <div class="bg-white rounded-2xl border border-slate-200/80 shadow-xs p-5 sm:p-6 space-y-4">
          <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 class="font-bold text-slate-900">Workspace Brand Profile</h2>
              <p class="text-xs text-slate-500">Used as automatic context for every AI-generated campaign</p>
            </div>
            <button (click)="saveBrand()" class="self-start sm:self-auto px-4 py-2 rounded-xl bg-[#0B1938] hover:bg-blue-900 text-white text-xs font-semibold cursor-pointer transition">
              Save Brand Profile
            </button>
          </div>
          <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <div>
              <label class="text-xs font-semibold text-slate-700">Business Name</label>
              <input [(ngModel)]="b.businessName" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Industry</label>
              <input [(ngModel)]="b.industry" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Brand Voice</label>
              <input [(ngModel)]="b.brandVoice" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div class="md:col-span-2">
              <label class="text-xs font-semibold text-slate-700">Description</label>
              <input [(ngModel)]="b.description" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">Target Audience</label>
              <input [(ngModel)]="b.targetAudience" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
          </div>
        </div>
      }
    </div>
  `
})
export class MarketingStudioComponent implements OnInit {
  private readonly api = inject(ApiService);
  brand = signal<BrandProfile | null>(null);
  products = signal<Product[]>([]);
  output = signal<GeneratedMarketingContent | null>(null);
  generating = signal(false);
  draftSaved = signal(false);

  gen = {
    topic: 'Winter collection launch — flat discount on hoodies',
    productId: '',
    campaignObjective: 'Drive Messenger orders',
    targetAudience: 'Dhaka & nationwide online shoppers',
    language: 'Both',
    tone: 'Friendly',
    platform: 'Facebook'
  };

  ngOnInit(): void {
    this.api.getBrandProfile().subscribe((b) => this.brand.set(b));
    this.api.getProducts().subscribe((p) => this.products.set(p));
  }

  generate() {
    this.generating.set(true);
    this.draftSaved.set(false);
    this.api.generateMarketingContent({
      ...this.gen,
      productId: this.gen.productId || null
    }).subscribe({
      next: (res) => {
        this.output.set(res);
        this.generating.set(false);
      },
      error: () => this.generating.set(false)
    });
  }

  saveAsDraft(lang: 'bn' | 'en') {
    const o = this.output();
    if (!o) return;
    this.api.createContentPost({
      title: o.title,
      headline: o.headline,
      caption: lang === 'bn' ? o.banglaCaption : o.englishCaption,
      callToAction: o.callToAction,
      hashtags: o.hashtags,
      imagePrompt: o.imagePrompt,
      platform: o.platform,
      productId: this.gen.productId || null
    }).subscribe(() => this.draftSaved.set(true));
  }

  saveBrand() {
    const b = this.brand();
    if (!b) return;
    this.api.saveBrandProfile(b).subscribe((updated) => this.brand.set(updated));
  }
}
