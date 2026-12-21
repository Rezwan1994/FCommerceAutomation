import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <div class="min-h-screen flex items-center justify-center bg-gradient-to-br from-[#071126] via-[#0B1938] to-[#0E2A5C] px-4 py-8 sm:py-12">
      <div class="w-full max-w-md bg-white rounded-2xl shadow-2xl border border-slate-200/80 overflow-hidden">
        <div class="bg-gradient-to-r from-[#0B1938] to-[#132C63] px-6 sm:px-8 py-6 text-white">
          <div class="flex items-center gap-3">
            <img src="qareebai-logo.jpg" alt="QareebAI" class="h-11 w-11 rounded-xl object-cover bg-white p-0.5 shrink-0 shadow-sm" />
            <div>
              <h1 class="text-xl font-bold tracking-tight">QareebAI</h1>
              <p class="text-xs text-cyan-300 font-medium">F-Commerce Automation</p>
            </div>
          </div>
        </div>

        <div class="p-6 sm:p-8">
          <div class="flex rounded-xl bg-slate-100 p-1 mb-6">
            <button
              type="button"
              (click)="mode.set('login')"
              class="flex-1 py-2 text-sm font-semibold rounded-lg transition-all cursor-pointer"
              [class]="mode() === 'login' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-500 hover:text-slate-800'">
              Sign In
            </button>
            <button
              type="button"
              (click)="mode.set('register')"
              class="flex-1 py-2 text-sm font-semibold rounded-lg transition-all cursor-pointer"
              [class]="mode() === 'register' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-500 hover:text-slate-800'">
              Create Workspace
            </button>
          </div>

          @if (error()) {
            <div class="mb-4 p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-sm">
              {{ error() }}
            </div>
          }

          <form (ngSubmit)="submit()" class="space-y-4">
            @if (mode() === 'register') {
              <div>
                <label class="block text-xs font-semibold text-slate-700 mb-1">Full Name</label>
                <input [(ngModel)]="fullName" name="fullName" required placeholder="e.g. Rafiqul Islam"
                  class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:ring-2 focus:ring-blue-500 focus:border-blue-500 outline-none transition" />
              </div>
              <div>
                <label class="block text-xs font-semibold text-slate-700 mb-1">Business / Page Name</label>
                <input [(ngModel)]="workspaceName" name="workspaceName" required placeholder="e.g. Dhaka Fashion Hub"
                  class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:ring-2 focus:ring-blue-500 focus:border-blue-500 outline-none transition" />
              </div>
            }

            <div>
              <label class="block text-xs font-semibold text-slate-700 mb-1">Email</label>
              <input [(ngModel)]="email" name="email" type="email" required placeholder="owner@bizpilot.ai"
                class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:ring-2 focus:ring-blue-500 focus:border-blue-500 outline-none transition" />
            </div>

            <div>
              <label class="block text-xs font-semibold text-slate-700 mb-1">Password</label>
              <input [(ngModel)]="password" name="password" type="password" required placeholder="••••••••"
                class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:ring-2 focus:ring-blue-500 focus:border-blue-500 outline-none transition" />
            </div>

            <button
              type="submit"
              [disabled]="loading()"
              class="w-full py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white font-semibold text-sm shadow-sm transition-all disabled:opacity-60 cursor-pointer">
              {{ loading() ? 'Please wait...' : (mode() === 'login' ? 'Sign In to Workspace' : 'Launch My AI Workspace') }}
            </button>
          </form>

          @if (mode() === 'login') {
            <div class="mt-6 pt-5 border-t border-slate-200">
              <div class="text-xs text-slate-500 mb-2">Seeded Bangladesh F-Commerce Demo Account:</div>
              <button
                type="button"
                (click)="fillDemo()"
                class="w-full py-2.5 px-3 rounded-xl bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-medium transition-colors cursor-pointer">
                Use Demo Owner (owner&#64;bizpilot.ai / Demo&#64;12345)
              </button>
            </div>
          }
        </div>
        <div class="mt-4 flex items-center justify-center gap-4 text-xs text-slate-400">
          <a routerLink="/privacy-policy" class="hover:text-white transition">Privacy Policy</a>
          <span>·</span>
          <a routerLink="/terms" class="hover:text-white transition">Terms of Service</a>
          <span>·</span>
          <a routerLink="/data-deletion" class="hover:text-white transition">Data Deletion</a>
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  mode = signal<'login' | 'register'>('login');
  loading = signal(false);
  error = signal<string | null>(null);

  fullName = '';
  workspaceName = '';
  email = 'owner@bizpilot.ai';
  password = 'Demo@12345';

  fillDemo() {
    this.email = 'owner@bizpilot.ai';
    this.password = 'Demo@12345';
    this.submit();
  }

  submit() {
    this.loading.set(true);
    this.error.set(null);

    const obs = this.mode() === 'login'
      ? this.auth.login(this.email, this.password)
      : this.auth.register(this.fullName, this.email, this.password, this.workspaceName);

    obs.subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err?.error?.message ?? 'Authentication failed. Check your credentials.');
      }
    });
  }
}
