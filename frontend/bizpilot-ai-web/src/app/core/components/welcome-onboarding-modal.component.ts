import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { GuidedTourService, TourId } from '../services/guided-tour.service';

interface OnboardingStepCard {
  number: string;
  icon: string;
  route: string;
  tourId?: TourId;
  en: { title: string; subtitle: string };
  bn: { title: string; subtitle: string };
}

@Component({
  selector: 'app-welcome-onboarding-modal',
  standalone: true,
  template: `
    @if (tour.welcomeModalOpen()) {
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="welcome-tour-title"
        class="fixed inset-0 z-[100] flex items-center justify-center p-4 bg-[#0B1938]/65 backdrop-blur-xs animate-fade-in">
        <div class="relative w-full max-w-2xl rounded-3xl bg-white shadow-2xl border border-slate-200/90 overflow-hidden">
          <!-- Top Gradient Banner -->
          <div class="bg-gradient-to-r from-[#0B1938] via-[#102657] to-[#163B80] px-6 py-5 text-white">
            <div class="flex items-start justify-between gap-4">
              <div class="flex items-center gap-3">
                <div class="h-11 w-11 rounded-2xl bg-white/10 border border-white/20 flex items-center justify-center text-2xl shrink-0">
                  ✨
                </div>
                <div>
                  <span class="inline-flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-cyan-300">
                    {{ isBn ? 'কুইক স্টার্ট টিউটোরিয়াল' : 'Quick Start Tutorial' }}
                  </span>
                  <h2 id="welcome-tour-title" class="text-lg sm:text-xl font-bold leading-snug mt-0.5">
                    @if (isBn) {
                      স্বাগতম, {{ firstName }}! QareebAI সেটআপ করুন ৩ মিনিটে
                    } @else {
                      Welcome, {{ firstName }}! Launch your AI F-Commerce Store
                    }
                  </h2>
                </div>
              </div>

              <div class="flex items-center gap-2 shrink-0">
                <!-- EN / BN Toggle -->
                <div class="inline-flex rounded-xl bg-white/10 p-0.5 border border-white/15 text-xs font-semibold">
                  <button
                    type="button"
                    (click)="tour.setLanguage('en')"
                    class="px-2.5 py-1 rounded-lg transition cursor-pointer"
                    [class]="!isBn ? 'bg-white text-[#0B1938] shadow-xs' : 'text-slate-200 hover:text-white'">
                    EN
                  </button>
                  <button
                    type="button"
                    (click)="tour.setLanguage('bn')"
                    class="px-2.5 py-1 rounded-lg transition cursor-pointer"
                    [class]="isBn ? 'bg-white text-[#0B1938] shadow-xs' : 'text-slate-200 hover:text-white'">
                    বাংলা
                  </button>
                </div>

                <button
                  type="button"
                  (click)="skip()"
                  aria-label="Close tutorial"
                  class="h-8 w-8 rounded-xl bg-white/10 hover:bg-white/20 text-slate-200 hover:text-white flex items-center justify-center transition cursor-pointer">
                  ✕
                </button>
              </div>
            </div>

            <p class="mt-3 text-xs sm:text-sm text-slate-200/90 leading-relaxed">
              @if (isBn) {
                কাস্টমারদের মেসেঞ্জার রিপ্লাই, প্রোডাক্ট স্টক চেক এবং অর্ডার অটোমেশন চালু করতে নিচের ৪টি সহজ ধাপ অনুসরণ করুন অথবা সরাসরি Interactive Tour শুরু করুন।
              } @else {
                Automate Messenger replies, live BDT stock checks, and order capture. Follow these 4 quick steps—or start the interactive spotlight tour now.
              }
            </p>
          </div>

          <!-- 4-Step Interactive Roadmap -->
          <div class="p-6 bg-slate-50/70">
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
              @for (step of steps; track step.number) {
                <button
                  type="button"
                  (click)="jumpToStep(step)"
                  class="group text-left p-4 rounded-2xl bg-white border border-slate-200/90 hover:border-blue-400 hover:shadow-md transition-all cursor-pointer">
                  <div class="flex items-start gap-3">
                    <div class="h-10 w-10 rounded-xl bg-blue-50 group-hover:bg-blue-100 border border-blue-100 flex items-center justify-center text-lg shrink-0 transition-colors">
                      {{ step.icon }}
                    </div>
                    <div class="min-w-0 flex-1">
                      <div class="flex items-center justify-between gap-2">
                        <span class="text-[10px] font-bold uppercase tracking-wider text-blue-600">
                          {{ isBn ? 'ধাপ ' + step.number : 'Step ' + step.number }}
                        </span>
                        <span class="text-xs text-slate-400 group-hover:text-blue-600 transition-colors">→</span>
                      </div>
                      <div class="font-bold text-sm text-slate-900 mt-0.5">
                        {{ isBn ? step.bn.title : step.en.title }}
                      </div>
                      <p class="text-xs text-slate-500 mt-1 leading-relaxed">
                        {{ isBn ? step.bn.subtitle : step.en.subtitle }}
                      </p>
                    </div>
                  </div>
                </button>
              }
            </div>

            <!-- Footer Actions -->
            <div class="mt-6 pt-4 border-t border-slate-200 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-3">
              <div class="flex items-center gap-2 text-xs text-slate-500">
                <span class="inline-block h-2 w-2 rounded-full bg-cyan-500"></span>
                @if (isBn) {
                  যেকোনো সময় <strong class="text-slate-700">✨ Guide Tour</strong> বাটন থেকে আবার দেখতে পারবেন
                } @else {
                  You can replay anytime using the <strong class="text-slate-700">✨ Guide Tour</strong> button
                }
              </div>

              <div class="flex items-center justify-end gap-2.5">
                <button
                  type="button"
                  (click)="skip()"
                  class="px-4 py-2.5 rounded-xl bg-white hover:bg-slate-100 border border-slate-200 text-slate-700 text-sm font-semibold transition cursor-pointer">
                  {{ isBn ? 'পরে দেখব' : 'Skip for now' }}
                </button>
                <button
                  type="button"
                  (click)="startDashboardTour()"
                  class="px-5 py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-sm transition cursor-pointer">
                  {{ isBn ? '✨ ইন্টারেক্টিভ ট্যুর শুরু করুন →' : '✨ Start Interactive Tour →' }}
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    }
  `
})
export class WelcomeOnboardingModalComponent {
  readonly tour = inject(GuidedTourService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly steps: OnboardingStepCard[] = [
    {
      number: '1',
      icon: '🔗',
      route: '/settings',
      tourId: 'settings',
      en: {
        title: 'Connect Facebook Page',
        subtitle: 'Link your business page securely via Meta OAuth to receive Messenger chats.'
      },
      bn: {
        title: 'ফেসবুক পেজ কানেক্ট করুন',
        subtitle: 'মেসেঞ্জার চ্যাট রিসিভ করতে Meta OAuth দিয়ে আপনার বিজনেস পেজ যুক্ত করুন।'
      }
    },
    {
      number: '2',
      icon: '🤖',
      route: '/ai-agents',
      tourId: 'ai-agents',
      en: {
        title: 'Train AI Agent & FAQs',
        subtitle: 'Customize Bangla/English tone, delivery rules, and authorized sales tools.'
      },
      bn: {
        title: 'AI এজেন্ট ও FAQ ট্রেইন করুন',
        subtitle: 'বাংলা/ইংরেজি টোন, ডেলিভারি নিয়ম এবং সেলস টুলস কাস্টমাইজ করুন।'
      }
    },
    {
      number: '3',
      icon: '📦',
      route: '/products',
      en: {
        title: 'Add Products & Live Stock',
        subtitle: 'Add sizes, colors, and BDT prices so AI checks real-time stock automatically.'
      },
      bn: {
        title: 'প্রোডাক্ট ও স্টক যোগ করুন',
        subtitle: 'সাইজ, কালার ও দাম যুক্ত করুন যাতে AI নিজে থেকেই লাইভ স্টক চেক করতে পারে।'
      }
    },
    {
      number: '4',
      icon: '💬',
      route: '/inbox',
      tourId: 'inbox',
      en: {
        title: 'Test in Unified Inbox',
        subtitle: 'Simulate a customer message and watch AI reply or take over in 1 click.'
      },
      bn: {
        title: 'Inbox-এ লাইভ টেস্ট করুন',
        subtitle: 'টেস্ট মেসেজ পাঠিয়ে AI রিপ্লাই দেখুন এবং ১ ক্লিকে হিউম্যান হ্যান্ডঅফ পরীক্ষা করুন।'
      }
    }
  ];

  get isBn(): boolean {
    return this.tour.language() === 'bn';
  }

  get firstName(): string {
    const full = this.auth.user()?.fullName?.trim();
    return full ? full.split(/\s+/)[0] : 'there';
  }

  skip(): void {
    this.tour.markWelcomeSeen();
  }

  startDashboardTour(): void {
    this.tour.markWelcomeSeen();
    const go = () => setTimeout(() => this.tour.startTour('dashboard', true), 250);
    if (this.router.url.startsWith('/dashboard')) {
      go();
    } else {
      this.router.navigate(['/dashboard']).then(go);
    }
  }

  jumpToStep(step: OnboardingStepCard): void {
    this.tour.markWelcomeSeen();
    this.router.navigate([step.route]).then(() => {
      if (step.tourId) {
        setTimeout(() => this.tour.startTour(step.tourId!, true), 350);
      }
    });
  }
}
