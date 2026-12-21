import { Injectable, inject, signal } from '@angular/core';
import { Alignment, driver, DriveStep, Driver, Side } from 'driver.js';
import { AuthService } from '../auth/auth.service';

export type TourId = 'dashboard' | 'ai-agents' | 'inbox' | 'settings';
export type TourLanguage = 'en' | 'bn';

interface BilingualStep {
  element?: string;
  side?: Side;
  align?: Alignment;
  en: { title: string; description: string };
  bn: { title: string; description: string };
}

const LANG_KEY = 'bizpilot_tour_lang';

const TOUR_STEPS: Record<TourId, BilingualStep[]> = {
  dashboard: [
    {
      element: '[data-tour="workspace-switcher"]',
      side: 'right',
      align: 'start',
      en: {
        title: '🏢 Workspace Switcher',
        description: 'Manage multiple F-Commerce stores from one login. Switch workspaces anytime without losing your session.'
      },
      bn: {
        title: '🏢 ওয়ার্কস্পেস সুইচার',
        description: 'একই অ্যাকাউন্ট থেকে একাধিক F-Commerce স্টোর পরিচালনা করুন। যেকোনো সময় ওয়ার্কস্পেস পরিবর্তন করতে পারবেন।'
      }
    },
    {
      element: '[data-tour="dashboard-kpis"]',
      side: 'bottom',
      align: 'center',
      en: {
        title: '📊 Live Business KPIs',
        description: 'Track active Messenger conversations, BDT order revenue, live catalog stock, and AI token usage in real time.'
      },
      bn: {
        title: '📊 লাইভ বিজনেস KPI',
        description: 'চলমান মেসেঞ্জার চ্যাট, মোট অর্ডার (৳), লাইভ প্রোডাক্ট স্টক এবং AI ব্যবহারের হিসাব রিয়েল-টাইমে দেখুন।'
      }
    },
    {
      element: '[data-tour="dashboard-plan"]',
      side: 'top',
      align: 'start',
      en: {
        title: '📈 Plan Allowance & AI Credits',
        description: 'Monitor your connected Facebook Pages, monthly AI credits, products, and team seats at a glance.'
      },
      bn: {
        title: '📈 প্ল্যান লিমিট ও AI ক্রেডিট',
        description: 'কানেক্টেড ফেসবুক পেজ, মাসিক AI ক্রেডিট, প্রোডাক্ট সংখ্যা এবং টিম মেম্বার লিমিট এখান থেকে নজরে রাখুন।'
      }
    },
    {
      element: '[data-tour="dashboard-simulator-cta"]',
      side: 'left',
      align: 'center',
      en: {
        title: '🚀 Test End-to-End AI Sales',
        description: 'Jump straight into the Inbox Simulator to test Bangla/English customer queries against your live inventory.'
      },
      bn: {
        title: '🚀 AI সেলস টেস্ট করুন',
        description: 'সরাসরি Inbox Simulator-এ গিয়ে বাংলা বা ইংরেজিতে কাস্টমারের মতো মেসেজ পাঠিয়ে লাইভ AI রিপ্লাই পরীক্ষা করুন।'
      }
    },
    {
      element: '[data-tour="sidebar-nav"]',
      side: 'right',
      align: 'start',
      en: {
        title: '🧭 All Automation Modules',
        description: 'Navigate between Unified Inbox, AI Agent & KB, Products, Leads CRM, Orders, and AI Marketing Studio.'
      },
      bn: {
        title: '🧭 সব অটোমেশন মডিউল',
        description: 'Unified Inbox, AI Agent ও Knowledge Base, Products, Leads CRM, Orders এবং Marketing Studio-তে সহজে যান।'
      }
    },
    {
      element: '[data-tour="nav-settings"]',
      side: 'right',
      align: 'end',
      en: {
        title: '⚙️ Connect Your Facebook Page',
        description: 'Head to Settings & Meta to securely connect your Facebook Page via Meta OAuth and go live in minutes.'
      },
      bn: {
        title: '⚙️ ফেসবুক পেজ কানেক্ট করুন',
        description: 'Settings & Meta পেজ থেকে নিরাপদে Meta OAuth-এর মাধ্যমে আপনার ফেসবুক পেজ কানেক্ট করে অটোমেশন চালু করুন।'
      }
    }
  ],
  'ai-agents': [
    {
      element: '[data-tour="ai-agent-config"]',
      side: 'bottom',
      align: 'start',
      en: {
        title: '🤖 AI Persona & Instructions',
        description: 'Set your AI assistant name, Bangla/English language preference, brand tone, and custom sales instructions.'
      },
      bn: {
        title: '🤖 AI পার্সোনা ও নির্দেশনা',
        description: 'আপনার AI অ্যাসিস্ট্যান্টের নাম, বাংলা/ইংরেজি ভাষা, ব্র্যান্ড টোন এবং কাস্টম সেলস নির্দেশনা এখানে সেট করুন।'
      }
    },
    {
      element: '[data-tour="ai-agent-tools"]',
      side: 'top',
      align: 'start',
      en: {
        title: '🛠️ Authorized Business Tools',
        description: 'Control exactly what your AI can do—search products, check live stock, capture leads, create orders, or hand off to humans.'
      },
      bn: {
        title: '🛠️ বিজনেস টুল পারমিশন',
        description: 'AI কী কী কাজ করতে পারবে তা নিয়ন্ত্রণ করুন—প্রোডাক্ট খোঁজা, স্টক চেক, লিড তৈরি, অর্ডার কনফার্ম বা হিউম্যান হ্যান্ডঅফ।'
      }
    },
    {
      element: '[data-tour="ai-agent-save"]',
      side: 'top',
      align: 'end',
      en: {
        title: '💾 Master Switch & Save',
        description: 'Toggle your AI agent ON/OFF, enable human handoff for sensitive issues, and click Save Agent to apply changes.'
      },
      bn: {
        title: '💾 মাস্টার সুইচ ও সেভ',
        description: 'AI এজেন্ট চালু/বন্ধ করুন, প্রয়োজনে Human Handoff অন রাখুন এবং Save Agent বাটনে ক্লিক করে পরিবর্তন সংরক্ষণ করুন।'
      }
    },
    {
      element: '[data-tour="ai-agent-sandbox"]',
      side: 'left',
      align: 'start',
      en: {
        title: '🧪 Live AI Test Sandbox',
        description: 'Test your AI right here before going live. See exact replies, product images, token usage, and invoked tools.'
      },
      bn: {
        title: '🧪 লাইভ AI টেস্ট স্যান্ডবক্স',
        description: 'লাইভে যাওয়ার আগেই এখানে প্রশ্ন করে AI-এর রিপ্লাই, প্রোডাক্ট ছবি, টোকেন খরচ এবং ব্যবহৃত টুলগুলো যাচাই করুন।'
      }
    },
    {
      element: '[data-tour="ai-agent-kb"]',
      side: 'top',
      align: 'center',
      en: {
        title: '📚 Knowledge Base (FAQs & Policies)',
        description: 'Add your delivery charges, return policy, bKash/Nagad rules, and FAQs so the AI answers accurately every time.'
      },
      bn: {
        title: '📚 নলেজ বেস (FAQ ও পলিসি)',
        description: 'ডেলিভারি চার্জ, রিটার্ন পলিসি, বিকাশ/নগদ নিয়ম ও সাধারণ প্রশ্ন যোগ করুন যাতে AI সবসময় সঠিক উত্তর দেয়।'
      }
    }
  ],
  inbox: [
    {
      element: '[data-tour="inbox-simulate"]',
      side: 'bottom',
      align: 'end',
      en: {
        title: '💬 Simulate Facebook Message',
        description: 'Test incoming Messenger customer messages without needing a live Facebook Page right away.'
      },
      bn: {
        title: '💬 ফেসবুক মেসেজ সিমুলেট করুন',
        description: 'লাইভ পেজ ছাড়াই এখান থেকে টেস্ট মেসেজ পাঠিয়ে মেসেঞ্জার ও AI অটো-রিপ্লাই পরীক্ষা করতে পারবেন।'
      }
    },
    {
      element: '[data-tour="inbox-filters"]',
      side: 'bottom',
      align: 'start',
      en: {
        title: '🔍 Search & Queue Filters',
        description: 'Quickly find customers or switch between All, Assigned to me, and Unassigned conversations.'
      },
      bn: {
        title: '🔍 সার্চ ও ফিল্টার',
        description: 'কাস্টমার খুঁজুন অথবা All, Assigned ও Unassigned কথোপকথন আলাদা করে দেখুন।'
      }
    },
    {
      element: '[data-tour="inbox-list"]',
      side: 'right',
      align: 'start',
      en: {
        title: '📋 Live Conversation Queue',
        description: 'See unread badges and whether each chat is handled by 🤖 AI Active, ⏸ AI Paused, or 👤 Human Agent.'
      },
      bn: {
        title: '📋 লাইভ চ্যাট তালিকা',
        description: 'প্রতিটি চ্যাটে AI চালু আছে নাকি হিউম্যান এজেন্ট হ্যান্ডেল করছে তা ব্যাজ দেখেই বুঝতে পারবেন।'
      }
    },
    {
      element: '[data-tour="inbox-thread"]',
      side: 'left',
      align: 'center',
      en: {
        title: '⚡ Instant Human Takeover',
        description: 'Open any chat to reply manually, pause or resume AI in 1 click, add internal notes, or create an order.'
      },
      bn: {
        title: '⚡ ১ ক্লিকে Human Takeover',
        description: 'যেকোনো চ্যাট খুলে নিজে রিপ্লাই দিন, ১ ক্লিকে AI পজ/রিজিউম করুন, নোট রাখুন অথবা অর্ডার তৈরি করুন।'
      }
    }
  ],
  settings: [
    {
      element: '[data-tour="settings-meta-oauth"]',
      side: 'bottom',
      align: 'end',
      en: {
        title: '🔗 Connect via Meta OAuth',
        description: 'Securely link your Facebook Pages in 1 click. Page tokens are encrypted with AES-256-GCM on the server.'
      },
      bn: {
        title: '🔗 Meta OAuth দিয়ে পেজ যুক্ত করুন',
        description: '১ ক্লিকে আপনার ফেসবুক পেজ কানেক্ট করুন। পেজ টোকেন সার্ভারে AES-256-GCM এনক্রিপশনে নিরাপদ থাকে।'
      }
    },
    {
      element: '[data-tour="settings-channels"]',
      side: 'top',
      align: 'center',
      en: {
        title: '📄 Connected Pages & Webhooks',
        description: 'Check connection health, webhook subscription status, and disconnect any page whenever needed.'
      },
      bn: {
        title: '📄 কানেক্টেড পেজ ও ওয়েবহুক',
        description: 'আপনার যুক্ত পেজগুলোর স্ট্যাটাস এবং ওয়েবহুক সাবস্ক্রিপশন এখান থেকে দেখুন ও ম্যানেজ করুন।'
      }
    },
    {
      element: '[data-tour="settings-manual"]',
      side: 'top',
      align: 'start',
      en: {
        title: '🧪 Manual / Sandbox Page Setup',
        description: 'Testing locally or in staging? Connect a page directly using a Page ID and access token here.'
      },
      bn: {
        title: '🧪 ম্যানুয়াল / স্যান্ডবক্স সেটআপ',
        description: 'লোকাল বা টেস্টিংয়ের জন্য সরাসরি Page ID এবং Access Token দিয়েও পেজ যুক্ত করতে পারবেন।'
      }
    }
  ]
};

@Injectable({ providedIn: 'root' })
export class GuidedTourService {
  private readonly auth = inject(AuthService);
  private activeDriver: Driver | null = null;
  private pendingTimer: ReturnType<typeof setTimeout> | null = null;

  readonly language = signal<TourLanguage>(this.loadLanguage());
  readonly welcomeModalOpen = signal(false);

  setLanguage(lang: TourLanguage): void {
    this.language.set(lang);
    try {
      localStorage.setItem(LANG_KEY, lang);
    } catch {
      // ignore storage errors
    }
  }

  private get userScope(): string {
    return this.auth.user()?.id ?? 'guest';
  }

  private welcomeKey(): string {
    return `bizpilot_welcome_seen:${this.userScope}`;
  }

  private tourKey(tourId: TourId): string {
    return `bizpilot_tour_done:${this.userScope}:${tourId}`;
  }

  hasSeenWelcome(): boolean {
    try {
      return localStorage.getItem(this.welcomeKey()) === '1';
    } catch {
      return true;
    }
  }

  markWelcomeSeen(): void {
    try {
      localStorage.setItem(this.welcomeKey(), '1');
    } catch {
      // ignore
    }
    this.welcomeModalOpen.set(false);
  }

  openWelcomeModal(): void {
    this.destroyActiveTour();
    this.welcomeModalOpen.set(true);
  }

  maybeShowWelcomeOnFirstVisit(): void {
    if (!this.auth.isAuthenticated()) return;
    if (!this.hasSeenWelcome()) {
      this.welcomeModalOpen.set(true);
    }
  }

  hasCompletedTour(tourId: TourId): boolean {
    try {
      return localStorage.getItem(this.tourKey(tourId)) === '1';
    } catch {
      return true;
    }
  }

  markTourCompleted(tourId: TourId): void {
    try {
      localStorage.setItem(this.tourKey(tourId), '1');
    } catch {
      // ignore
    }
  }

  resetAllTours(): void {
    try {
      const scope = this.userScope;
      localStorage.removeItem(`bizpilot_welcome_seen:${scope}`);
      (['dashboard', 'ai-agents', 'inbox', 'settings'] as TourId[]).forEach((id) => {
        localStorage.removeItem(`bizpilot_tour_done:${scope}:${id}`);
      });
    } catch {
      // ignore
    }
  }

  /**
   * Auto-launches a page's spotlight tour only on the user's first visit to that page
   * (skipped while the first-time Welcome modal is open so dialogs never overlap).
   */
  autoStartPageTour(tourId: TourId, delayMs = 450): void {
    if (this.welcomeModalOpen() || this.hasCompletedTour(tourId)) {
      return;
    }
    this.clearPendingTimer();
    this.pendingTimer = setTimeout(() => {
      if (!this.welcomeModalOpen() && !this.hasCompletedTour(tourId)) {
        this.startTour(tourId, false);
      }
    }, delayMs);
  }

  startTour(tourId: TourId, force = true): void {
    if (!force && this.hasCompletedTour(tourId)) {
      return;
    }

    this.clearPendingTimer();
    this.destroyActiveTour();
    this.welcomeModalOpen.set(false);

    const lang = this.language();
    const rawSteps = TOUR_STEPS[tourId] ?? [];

    const steps: DriveStep[] = rawSteps
      .filter((step) => !step.element || this.isVisibleElement(step.element))
      .map((step) => {
        const copy = step[lang];
        return {
          element: step.element,
          popover: {
            title: copy.title,
            description: copy.description,
            side: step.side ?? 'bottom',
            align: step.align ?? 'center'
          }
        };
      });

    if (steps.length === 0) {
      return;
    }

    const isBn = lang === 'bn';
    this.activeDriver = driver({
      showProgress: true,
      animate: true,
      allowClose: true,
      overlayColor: '#0B1938',
      overlayOpacity: 0.62,
      stagePadding: 8,
      stageRadius: 14,
      popoverClass: 'bizpilot-tour-popover',
      progressText: isBn ? '{{current}} / {{total}}' : '{{current}} of {{total}}',
      prevBtnText: isBn ? '← পেছনে' : '← Back',
      nextBtnText: isBn ? 'পরবর্তী →' : 'Next →',
      doneBtnText: isBn ? '✓ বুঝেছি' : '✓ Got It',
      steps,
      onDestroyed: () => {
        this.markTourCompleted(tourId);
        this.activeDriver = null;
      }
    });

    this.activeDriver.drive();
  }

  destroyActiveTour(): void {
    this.clearPendingTimer();
    if (this.activeDriver) {
      this.activeDriver.destroy();
      this.activeDriver = null;
    }
  }

  private clearPendingTimer(): void {
    if (this.pendingTimer) {
      clearTimeout(this.pendingTimer);
      this.pendingTimer = null;
    }
  }

  private isVisibleElement(selector: string): boolean {
    const el = document.querySelector(selector) as HTMLElement | null;
    if (!el) return false;
    const rect = el.getBoundingClientRect();
    return rect.width > 0 && rect.height > 0;
  }

  private loadLanguage(): TourLanguage {
    try {
      const saved = localStorage.getItem(LANG_KEY);
      return saved === 'bn' ? 'bn' : 'en';
    } catch {
      return 'en';
    }
  }
}
