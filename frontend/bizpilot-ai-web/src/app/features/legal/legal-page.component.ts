import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

type LegalPageType = 'privacy' | 'terms' | 'deletion';

@Component({
  selector: 'app-legal-page',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="min-h-screen bg-slate-50 text-slate-900 flex flex-col">
      <!-- Public Header -->
      <header class="sticky top-0 z-40 backdrop-blur bg-white/90 border-b border-slate-200/80">
        <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 h-16 flex items-center justify-between gap-4">
          <a routerLink="/" class="flex items-center gap-2.5">
            <img src="qareebai-logo.jpg" alt="QareebAI" class="h-10 w-10 rounded-xl object-cover border border-slate-200 bg-white shadow-xs" />
            <span class="font-bold leading-tight text-slate-900">QareebAI<small class="block text-[10px] font-medium text-slate-500">F-Commerce Automation</small></span>
          </a>
          <div class="flex items-center gap-2 text-xs sm:text-sm font-semibold">
            <a routerLink="/" class="px-3 py-1.5 rounded-xl text-slate-600 hover:bg-slate-100 transition">Home</a>
            <a routerLink="/login" class="px-3.5 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white shadow-xs transition">Sign in</a>
          </div>
        </div>
      </header>

      <!-- Main Content -->
      <main class="flex-1 w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-8 sm:py-12">
        <!-- Quick Sub-nav -->
        <div class="flex flex-wrap gap-2 mb-6">
          <a routerLink="/privacy-policy"
            class="px-4 py-2 rounded-xl text-xs sm:text-sm font-semibold border transition"
            [class]="page() === 'privacy' ? 'bg-[#0B1938] text-white border-[#0B1938]' : 'bg-white text-slate-600 border-slate-200 hover:border-blue-300'">
            Privacy Policy
          </a>
          <a routerLink="/terms"
            class="px-4 py-2 rounded-xl text-xs sm:text-sm font-semibold border transition"
            [class]="page() === 'terms' ? 'bg-[#0B1938] text-white border-[#0B1938]' : 'bg-white text-slate-600 border-slate-200 hover:border-blue-300'">
            Terms of Service
          </a>
          <a routerLink="/data-deletion"
            class="px-4 py-2 rounded-xl text-xs sm:text-sm font-semibold border transition"
            [class]="page() === 'deletion' ? 'bg-[#0B1938] text-white border-[#0B1938]' : 'bg-white text-slate-600 border-slate-200 hover:border-blue-300'">
            User Data Deletion
          </a>
        </div>

        <article class="bg-white rounded-3xl border border-slate-200/80 shadow-xs p-6 sm:p-10 space-y-6">
          @if (page() === 'privacy') {
            <div class="border-b border-slate-100 pb-5">
              <span class="text-xs font-bold uppercase tracking-wider text-blue-600">Legal & Meta Compliance</span>
              <h1 class="mt-2 text-2xl sm:text-4xl font-extrabold text-slate-900">Privacy Policy</h1>
              <p class="mt-1 text-xs sm:text-sm text-slate-500">Effective Date: December 2026 · Platform: QareebAI (sellmate.bondhonmideacenter.com)</p>
            </div>

            <div class="space-y-5 text-sm sm:text-base text-slate-700 leading-relaxed">
              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">1. Overview</h2>
                <p>QareebAI ("we", "our", "us") provides a multi-tenant AI-powered business automation and Facebook Messenger inbox platform for online sellers. This Privacy Policy explains how we collect, use, store, and protect information when you use QareebAI or connect your Facebook Page through Meta OAuth.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">2. Information We Collect</h2>
                <ul class="list-disc pl-5 space-y-1.5">
                  <li><strong>Account & Workspace Data:</strong> Name, email address, workspace name, and role-based team membership details provided during registration or team invitation.</li>
                  <li><strong>Meta / Facebook Page Data (via Authorized OAuth):</strong> When a business owner connects a Facebook Page using Meta permissions (<code>pages_show_list</code>, <code>pages_messaging</code>, <code>pages_manage_metadata</code>, <code>pages_read_engagement</code>), we store the Page ID, Page display name, webhook subscription status, and an encrypted Page Access Token.</li>
                  <li><strong>Messenger Conversation Data:</strong> Incoming and outgoing Messenger messages, message attachments (such as customer product photos), and sender identifiers (PSID / display name) solely for the connected Page so the business can view and reply in the Unified Inbox.</li>
                  <li><strong>Business Catalog & Order Data:</strong> Products, inventory quantities, leads, and customer order details entered by the business or captured during authorized customer conversations.</li>
                </ul>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">3. How We Use Information</h2>
                <ul class="list-disc pl-5 space-y-1.5">
                  <li>To display and manage Facebook Messenger conversations in your workspace's Unified Inbox.</li>
                  <li>To generate AI-assisted customer support and sales replies grounded in your business's live product catalog and knowledge base.</li>
                  <li>To create leads and orders requested by customers and send order receipts back through Messenger.</li>
                  <li>We <strong>never</strong> sell Meta user data, never share your Page tokens with third parties, and never use customer Messenger data for third-party advertising or cross-tenant AI training.</li>
                </ul>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">4. Data Security & Multi-Tenant Isolation</h2>
                <p>All Facebook Page access tokens are encrypted at rest using AES-256-GCM and are never exposed to browser clients. Webhook payloads are verified using HMAC-SHA256 (<code>X-Hub-Signature-256</code>). Each business workspace is isolated by tenant boundaries at both the application and database levels.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">5. Data Retention & Deletion</h2>
                <p>You may disconnect your Facebook Page at any time from <strong>Settings → Connected Facebook Pages</strong> or revoke access directly in your Facebook Business Integrations settings. To request permanent deletion of your data, follow our <a routerLink="/data-deletion" class="text-blue-600 font-semibold underline">User Data Deletion Instructions</a>.</p>
              </section>
            </div>
          }

          @if (page() === 'terms') {
            <div class="border-b border-slate-100 pb-5">
              <span class="text-xs font-bold uppercase tracking-wider text-blue-600">Legal</span>
              <h1 class="mt-2 text-2xl sm:text-4xl font-extrabold text-slate-900">Terms of Service</h1>
              <p class="mt-1 text-xs sm:text-sm text-slate-500">Effective Date: December 2026 · QareebAI</p>
            </div>

            <div class="space-y-5 text-sm sm:text-base text-slate-700 leading-relaxed">
              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">1. Acceptance of Terms</h2>
                <p>By creating an account or connecting a Facebook Page to QareebAI, you agree to these Terms of Service and confirm that you are authorized to manage the business workspace and connected social pages.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">2. Authorized Meta & Messenger Usage</h2>
                <p>You must comply with Meta Platform Terms, Developer Policies, and Messenger Platform Policies. You may only connect Facebook Pages that you own or have explicit administrative authorization to manage. Automated replies must only be used for legitimate customer support, product inquiries, and order handling.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">3. AI Assistant & Human Oversight</h2>
                <p>QareebAI provides AI-generated responses using your configured catalog and instructions, along with instant human takeover controls. Workspace owners are responsible for reviewing product pricing, inventory accuracy, and confirming customer orders.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">4. Subscriptions & Usage Limits</h2>
                <p>Access to connected Pages, team seats, product limits, and monthly AI credits is governed by your active subscription plan. If AI credits are exhausted, the human Unified Inbox remains available.</p>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">5. Account Termination & Data Removal</h2>
                <p>You may stop using QareebAI and disconnect your Pages at any time. We reserve the right to suspend workspaces that violate Meta policies, send spam, or abuse platform resources.</p>
              </section>
            </div>
          }

          @if (page() === 'deletion') {
            <div class="border-b border-slate-100 pb-5">
              <span class="text-xs font-bold uppercase tracking-wider text-blue-600">Meta Compliance & User Rights</span>
              <h1 class="mt-2 text-2xl sm:text-4xl font-extrabold text-slate-900">User Data Deletion Instructions</h1>
              <p class="mt-1 text-xs sm:text-sm text-slate-500">How to remove QareebAI access and delete your Facebook / Messenger data</p>
            </div>

            @if (deletionCode(); as code) {
              <div class="p-4 sm:p-5 rounded-2xl bg-blue-50 border border-blue-200 text-blue-900 space-y-1">
                <div class="font-bold text-sm sm:text-base">✓ Data Deletion Request Received</div>
                <p class="text-xs sm:text-sm">Your Meta data deletion request has been logged and processed.</p>
                <p class="text-xs font-mono bg-white/80 inline-block px-2.5 py-1 rounded-lg border border-blue-200 mt-1">Confirmation Code: {{ code }}</p>
              </div>
            }

            <div class="space-y-5 text-sm sm:text-base text-slate-700 leading-relaxed">
              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">Option 1: Disconnect Directly Inside QareebAI</h2>
                <ol class="list-decimal pl-5 space-y-1.5">
                  <li>Sign in to your QareebAI workspace at <strong>sellmate.bondhonmideacenter.com</strong>.</li>
                  <li>Go to <strong>Settings → Connected Facebook Pages</strong>.</li>
                  <li>Click <strong>Disconnect</strong> next to your Facebook Page. This immediately stops webhook ingestion and invalidates stored channel access.</li>
                </ol>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">Option 2: Remove QareebAI from Facebook Settings</h2>
                <ol class="list-decimal pl-5 space-y-1.5">
                  <li>Open your Facebook Account → <strong>Settings &amp; Privacy → Settings</strong>.</li>
                  <li>Go to <strong>Security and Login → Business Integrations</strong> (or <strong>Apps and Websites</strong>).</li>
                  <li>Find <strong>QareebAI</strong> in the list and click <strong>Remove</strong>.</li>
                  <li>If you click <strong>Send Data Deletion Request</strong> on Facebook, Facebook automatically sends a signed request to our callback endpoint (<code>/api/v1/webhooks/meta/data-deletion</code>) and provides you with a confirmation code.</li>
                </ol>
              </section>

              <section class="space-y-2">
                <h2 class="text-lg font-bold text-slate-900">Option 3: Request Full Workspace & Message Deletion</h2>
                <p>To request complete removal of all historical conversation records, leads, orders, and workspace account data from our database, contact your workspace administrator or reach out via the Demo / Contact form on our <a routerLink="/" class="text-blue-600 font-semibold underline">home page</a> with your workspace email and Page ID. Deletion requests are completed within 7 business days.</p>
              </section>
            </div>
          }
        </article>
      </main>

      <!-- Footer -->
      <footer class="bg-[#060F24] text-slate-400 text-sm">
        <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-6 flex flex-wrap items-center justify-between gap-3">
          <span>© {{ year }} QareebAI · Your Business. Your AI. Your Growth.</span>
          <span class="flex flex-wrap gap-4">
            <a routerLink="/privacy-policy" class="hover:text-white transition">Privacy Policy</a>
            <a routerLink="/terms" class="hover:text-white transition">Terms of Service</a>
            <a routerLink="/data-deletion" class="hover:text-white transition">Data Deletion</a>
          </span>
        </div>
      </footer>
    </div>
  `
})
export class LegalPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  page = signal<LegalPageType>('privacy');
  deletionCode = signal<string | null>(null);
  year = new Date().getFullYear();

  ngOnInit(): void {
    this.route.data.subscribe((d) => {
      if (d['page']) this.page.set(d['page'] as LegalPageType);
    });
    this.route.queryParamMap.subscribe((q) => {
      this.deletionCode.set(q.get('code'));
    });
  }
}
