import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/services/api.service';
import { SubscriptionPlanDto } from '../../core/models/api.models';

/**
 * EDIT ME: your WhatsApp number in international format without "+" or spaces.
 * The "Request a demo" form opens WhatsApp with the visitor's details pre-filled.
 */
const WHATSAPP_NUMBER = '8801XXXXXXXXX';

type Lang = 'en' | 'bn';

interface Feature { icon: string; title: string; text: string; }
interface Step { title: string; text: string; }
interface Plan { name: string; price: string; unit: string; tagline: string; items: string[]; highlight?: boolean; cta: string; }
interface Faq { q: string; a: string; }

interface Content {
  nav: { features: string; how: string; pricing: string; faq: string; contact: string; signIn: string; dashboard: string };
  hero: { eyebrow: string; title: string; titleEm: string; lead: string; cta: string; cta2: string; priceNote: string };
  chat: { customer: string; ai: string; product: string; price: string; stock: string; order: string; typing: string };
  trust: string[];
  featuresTitle: string; featuresEyebrow: string; features: Feature[];
  howTitle: string; howEyebrow: string; steps: Step[];
  bannerTitle: string; bannerText: string;
  pricingTitle: string; pricingText: string; plans: Plan[]; pricingNote: string;
  aboutTitle: string; aboutText: string; about: Feature[];
  faqTitle: string; faqs: Faq[];
  contact: { title: string; text: string; name: string; phone: string; page: string; msg: string; send: string; hint: string; defaultMsg: string; waIntro: string };
  footer: string;
}

const EN: Content = {
  nav: { features: 'Features', how: 'How it works', pricing: 'Pricing', faq: 'FAQ', contact: 'Contact', signIn: 'Sign in', dashboard: 'Open dashboard' },
  hero: {
    eyebrow: 'AI sales assistant for Facebook sellers',
    title: 'Sleeping or busy?',
    titleEm: 'Your page still sells.',
    lead: 'QareebAI answers Messenger customers in Bangla and English, checks live price and stock, sends product photos, and captures orders and leads while your team manages everything from one inbox.',
    cta: 'Request a demo', cta2: 'See how it works',
    priceNote: 'Plans start at ৳499 / month'
  },
  chat: {
    customer: 'Apnader black color-er shirt ache?',
    ai: 'জি, আমাদের Black Casual Shirt available আছে। দাম ৳১,২৫০। আপনার কোন size প্রয়োজন?',
    product: 'Black Casual Shirt', price: '৳1,250', stock: 'Stock: 25', order: 'Order Now', typing: 'AI checked live stock'
  },
  trust: ['Facebook Messenger', 'Bangla + English', 'Live stock & price', 'COD · bKash · Nagad'],
  featuresEyebrow: 'Everything in one workspace',
  featuresTitle: 'From the first message to the delivered order',
  features: [
    { icon: '💬', title: 'Unified real-time inbox', text: 'All Messenger conversations in one place with assignment, notes, status and unread counters. Agents can take over from the AI at any time.' },
    { icon: '🤖', title: 'AI that uses your real data', text: 'The assistant looks up your catalogue and inventory before it answers, so it never invents prices or stock. Sensitive requests are handed to a human.' },
    { icon: '🖼️', title: 'Product photos in chat', text: 'Ask for a specific product and the customer receives matching photo cards with price, stock and an Order Now button.' },
    { icon: '📦', title: 'Products & inventory', text: 'Variants by size and colour, stock history, low-stock alerts and bulk CSV import for hundreds of products at once.' },
    { icon: '🧾', title: 'Leads & orders for Bangladesh', text: 'Phone number normalisation, district and area, delivery charge, COD, and bKash / Nagad reference tracking.' },
    { icon: '✨', title: 'AI marketing studio', text: 'Generate Bangla and English captions, hashtags and creative ideas from your brand profile, then approve and schedule posts.' }
  ],
  howEyebrow: 'How it works',
  howTitle: 'Four steps, no extra work',
  steps: [
    { title: 'Connect your page', text: 'Link your Facebook Page securely. Tokens are encrypted and never shown in the browser.' },
    { title: 'Add your products', text: 'Create products or import a CSV with prices, stock and image links.' },
    { title: 'AI replies instantly', text: 'Customers get accurate answers with photos, in the language they write in.' },
    { title: 'Confirm and deliver', text: 'Your team confirms the order, tracks status and keeps stock accurate automatically.' }
  ],
  bannerTitle: 'Taking time off? Keep your orders moving.',
  bannerText: 'The AI assistant keeps answering, collecting names, phone numbers and addresses, and creating leads. You can pause it or take over any conversation with one click.',
  pricingTitle: 'Simple monthly plans in BDT',
  pricingText: 'Start small and upgrade when your page grows. The human inbox always stays online, even when AI credits run out.',
  plans: [
    { name: 'Starter', price: '৳499', unit: '/ month', tagline: 'For new F-commerce sellers', items: ['1 Facebook Page', '1 team member', 'Up to 100 products', 'AI inbox & human handover', 'Basic marketing studio'], cta: 'Start with Starter' },
    { name: 'Growth', price: '৳1,499', unit: '/ month', tagline: 'For growing businesses', items: ['2 Facebook Pages', '3 team members', 'Up to 1,000 products', 'Full marketing studio', 'Content scheduling'], highlight: true, cta: 'Choose Growth' },
    { name: 'Business', price: '৳2,999', unit: '/ month', tagline: 'For established stores', items: ['5 Facebook Pages', '10 team members', 'Up to 5,000 products', 'More AI credits', 'Advanced analytics'], cta: 'Choose Business' },
    { name: 'Agency', price: '৳5,999+', unit: '/ month', tagline: 'For agencies and teams', items: ['Many client pages', 'Larger teams', 'Custom limits', 'Onboarding support', 'Priority help'], cta: 'Talk to us' }
  ],
  pricingNote: 'Prices are monthly. Meta messaging charges, if any, are separate from the platform subscription.',
  aboutTitle: 'Built for Bangladeshi online sellers',
  aboutText: 'QareebAI is a multi-tenant platform: every shop’s data is isolated, access is role based, and the AI can only use the tools you allow.',
  about: [
    { icon: '🔒', title: 'Tenant isolation', text: 'Each workspace is separated at application and database level.' },
    { icon: '👥', title: 'Roles & permissions', text: 'Owner, admin, sales, support and marketing roles with the right access.' },
    { icon: '🛡️', title: 'AI safety rules', text: 'No invented prices or stock, no order confirmed before it is created, human escalation when unsure.' }
  ],
  faqTitle: 'Frequently asked questions',
  faqs: [
    { q: 'Can the AI answer in Bangla?', a: 'Yes. It replies in Bangla, English or Banglish, matching how the customer writes, and uses ৳ prices.' },
    { q: 'Will it make up prices or stock?', a: 'No. It must check your live catalogue and inventory first. If reliable data is missing, it hands the chat to your team.' },
    { q: 'Can my staff take over a chat?', a: 'Yes. Replying from the inbox switches the conversation to human handling, and you can resume the AI whenever you like.' },
    { q: 'I have 200+ products. Do I enter them one by one?', a: 'No. Upload one CSV with name, SKU, price, stock, size, colour and image link and the whole catalogue is created.' },
    { q: 'Do I need a technical person to connect Facebook?', a: 'No. You connect your Page from Settings. Meta app review is only needed before you serve the public at scale.' }
  ],
  contact: {
    title: 'Request a demo', text: 'Tell us about your page and we will show you QareebAI on your own products.',
    name: 'Your name', phone: 'Mobile number', page: 'Facebook Page / business name', msg: 'What would you like to automate?',
    send: 'Send on WhatsApp', hint: 'This opens WhatsApp with your details filled in.',
    defaultMsg: 'I would like a QareebAI demo.', waIntro: 'Demo request'
  },
  footer: 'Your Business. Your AI. Your Growth.'
};

const BN: Content = {
  nav: { features: 'ফিচার', how: 'কীভাবে কাজ করে', pricing: 'প্রাইসিং', faq: 'প্রশ্নোত্তর', contact: 'যোগাযোগ', signIn: 'সাইন ইন', dashboard: 'ড্যাশবোর্ড খুলুন' },
  hero: {
    eyebrow: 'ফেসবুক সেলারদের জন্য AI সেলস অ্যাসিস্ট্যান্ট',
    title: 'ঘুমিয়ে বা ব্যস্ত থাকলেও',
    titleEm: 'আপনার পেজ বিক্রি করে।',
    lead: 'QareebAI Messenger-এর কাস্টমারদের বাংলা ও ইংরেজিতে উত্তর দেয়, লাইভ দাম ও স্টক দেখে, প্রোডাক্টের ছবি পাঠায় এবং অর্ডার ও লিড সংগ্রহ করে — আর আপনার টিম সবকিছু একটি ইনবক্স থেকে সামলায়।',
    cta: 'ডেমো রিকোয়েস্ট করুন', cta2: 'কীভাবে কাজ করে দেখুন',
    priceNote: 'প্ল্যান শুরু মাত্র ৳৪৯৯ / মাস'
  },
  chat: {
    customer: 'Apnader black color-er shirt ache?',
    ai: 'জি, আমাদের Black Casual Shirt available আছে। দাম ৳১,২৫০। আপনার কোন size প্রয়োজন?',
    product: 'Black Casual Shirt', price: '৳১,২৫০', stock: 'স্টক: ২৫', order: 'অর্ডার করুন', typing: 'AI লাইভ স্টক চেক করেছে'
  },
  trust: ['Facebook Messenger', 'বাংলা + ইংরেজি', 'লাইভ স্টক ও দাম', 'COD · bKash · Nagad'],
  featuresEyebrow: 'সবকিছু একটি ওয়ার্কস্পেসে',
  featuresTitle: 'প্রথম মেসেজ থেকে ডেলিভারি পর্যন্ত',
  features: [
    { icon: '💬', title: 'রিয়েল-টাইম ইউনিফাইড ইনবক্স', text: 'সব Messenger কথোপকথন এক জায়গায় — অ্যাসাইন, নোট, স্ট্যাটাস ও আনরিড কাউন্টারসহ। যেকোনো সময় AI থেকে কথোপকথন নিজের হাতে নিতে পারবেন।' },
    { icon: '🤖', title: 'আপনার আসল ডাটায় চলা AI', text: 'উত্তর দেওয়ার আগে AI আপনার ক্যাটালগ ও ইনভেন্টরি দেখে নেয়, তাই দাম বা স্টক বানিয়ে বলে না। সংবেদনশীল বিষয় মানুষের কাছে যায়।' },
    { icon: '🖼️', title: 'চ্যাটেই প্রোডাক্টের ছবি', text: 'নির্দিষ্ট প্রোডাক্ট চাইলে কাস্টমার ছবি, দাম, স্টক ও “অর্ডার করুন” বাটনসহ কার্ড পায়।' },
    { icon: '📦', title: 'প্রোডাক্ট ও ইনভেন্টরি', text: 'সাইজ-কালার ভ্যারিয়েন্ট, স্টক হিস্ট্রি, লো-স্টক অ্যালার্ট এবং একসাথে শত শত প্রোডাক্টের CSV ইমপোর্ট।' },
    { icon: '🧾', title: 'বাংলাদেশের জন্য লিড ও অর্ডার', text: 'মোবাইল নম্বর নরমালাইজ, জেলা-এলাকা, ডেলিভারি চার্জ, COD এবং bKash / Nagad রেফারেন্স ট্র্যাকিং।' },
    { icon: '✨', title: 'AI মার্কেটিং স্টুডিও', text: 'ব্র্যান্ড প্রোফাইল থেকে বাংলা ও ইংরেজি ক্যাপশন, হ্যাশট্যাগ ও ক্রিয়েটিভ আইডিয়া বানান, তারপর অনুমোদন ও শিডিউল করুন।' }
  ],
  howEyebrow: 'কীভাবে কাজ করে',
  howTitle: 'চার ধাপ, বাড়তি ঝামেলা নেই',
  steps: [
    { title: 'পেজ কানেক্ট করুন', text: 'নিরাপদে Facebook Page যুক্ত করুন। টোকেন এনক্রিপ্টেড থাকে, ব্রাউজারে দেখা যায় না।' },
    { title: 'প্রোডাক্ট যোগ করুন', text: 'নিজে প্রোডাক্ট বানান অথবা দাম, স্টক ও ছবির লিংকসহ CSV ইমপোর্ট করুন।' },
    { title: 'AI সঙ্গে সঙ্গে উত্তর দেয়', text: 'কাস্টমার যে ভাষায় লেখে সেই ভাষায়, ছবিসহ সঠিক উত্তর পায়।' },
    { title: 'কনফার্ম ও ডেলিভারি', text: 'আপনার টিম অর্ডার কনফার্ম করে, স্ট্যাটাস ট্র্যাক করে — স্টক নিজে থেকেই আপডেট হয়।' }
  ],
  bannerTitle: 'ছুটিতে? অর্ডার চলতেই থাকুক।',
  bannerText: 'AI অ্যাসিস্ট্যান্ট উত্তর দিতে থাকে, নাম-ফোন-ঠিকানা সংগ্রহ করে এবং লিড তৈরি করে। এক ক্লিকে AI থামাতে বা কথোপকথন নিজের হাতে নিতে পারবেন।',
  pricingTitle: 'টাকায় সহজ মাসিক প্ল্যান',
  pricingText: 'ছোট থেকে শুরু করুন, পেজ বড় হলে আপগ্রেড করুন। AI ক্রেডিট শেষ হলেও হিউম্যান ইনবক্স সবসময় চালু থাকে।',
  plans: [
    { name: 'Starter', price: '৳৪৯৯', unit: '/ মাস', tagline: 'নতুন F-commerce সেলারদের জন্য', items: ['১টি Facebook Page', '১ জন টিম মেম্বার', '১০০টি পর্যন্ত প্রোডাক্ট', 'AI ইনবক্স ও হিউম্যান হ্যান্ডওভার', 'বেসিক মার্কেটিং স্টুডিও'], cta: 'Starter দিয়ে শুরু করুন' },
    { name: 'Growth', price: '৳১,৪৯৯', unit: '/ মাস', tagline: 'বেড়ে ওঠা ব্যবসার জন্য', items: ['২টি Facebook Page', '৩ জন টিম মেম্বার', '১,০০০টি পর্যন্ত প্রোডাক্ট', 'ফুল মার্কেটিং স্টুডিও', 'কন্টেন্ট শিডিউলিং'], highlight: true, cta: 'Growth নিন' },
    { name: 'Business', price: '৳২,৯৯৯', unit: '/ মাস', tagline: 'প্রতিষ্ঠিত স্টোরের জন্য', items: ['৫টি Facebook Page', '১০ জন টিম মেম্বার', '৫,০০০টি পর্যন্ত প্রোডাক্ট', 'বেশি AI ক্রেডিট', 'অ্যাডভান্সড অ্যানালিটিক্স'], cta: 'Business নিন' },
    { name: 'Agency', price: '৳৫,৯৯৯+', unit: '/ মাস', tagline: 'এজেন্সি ও বড় টিমের জন্য', items: ['অনেক ক্লায়েন্ট পেজ', 'বড় টিম', 'কাস্টম লিমিট', 'অনবোর্ডিং সাপোর্ট', 'প্রায়োরিটি সহায়তা'], cta: 'কথা বলুন' }
  ],
  pricingNote: 'দাম মাসিক। Meta-র মেসেজিং চার্জ (যদি থাকে) প্ল্যাটফর্ম সাবস্ক্রিপশন থেকে আলাদা।',
  aboutTitle: 'বাংলাদেশের অনলাইন সেলারদের জন্য তৈরি',
  aboutText: 'QareebAI একটি মাল্টি-টেন্যান্ট প্ল্যাটফর্ম: প্রতিটি দোকানের ডাটা আলাদা, অ্যাক্সেস রোল-ভিত্তিক, আর AI শুধু আপনার অনুমোদিত টুলই ব্যবহার করতে পারে।',
  about: [
    { icon: '🔒', title: 'ডাটা আইসোলেশন', text: 'প্রতিটি ওয়ার্কস্পেস অ্যাপ্লিকেশন ও ডাটাবেস লেভেলে আলাদা।' },
    { icon: '👥', title: 'রোল ও পারমিশন', text: 'ওনার, অ্যাডমিন, সেলস, সাপোর্ট ও মার্কেটিং — প্রত্যেকের জন্য সঠিক অ্যাক্সেস।' },
    { icon: '🛡️', title: 'AI সেফটি রুল', text: 'বানানো দাম/স্টক নয়, অর্ডার তৈরির আগে কনফার্ম নয়, অনিশ্চিত হলে মানুষের কাছে হ্যান্ডওভার।' }
  ],
  faqTitle: 'সচরাচর জিজ্ঞাসা',
  faqs: [
    { q: 'AI কি বাংলায় উত্তর দিতে পারে?', a: 'হ্যাঁ। কাস্টমার যেভাবে লেখে — বাংলা, ইংরেজি বা বাংলিশ — সেভাবেই উত্তর দেয় এবং ৳ দামে বলে।' },
    { q: 'AI কি দাম বা স্টক বানিয়ে বলবে?', a: 'না। আগে আপনার লাইভ ক্যাটালগ ও ইনভেন্টরি দেখতে হয়। নির্ভরযোগ্য তথ্য না পেলে চ্যাট আপনার টিমের কাছে চলে যায়।' },
    { q: 'আমার স্টাফ কি চ্যাট নিজে নিতে পারবে?', a: 'হ্যাঁ। ইনবক্স থেকে রিপ্লাই দিলেই কথোপকথন হিউম্যান হ্যান্ডলিংয়ে চলে যায়, চাইলে আবার AI চালু করা যায়।' },
    { q: '২০০+ প্রোডাক্ট থাকলে কি একটা একটা করে দিতে হবে?', a: 'না। নাম, SKU, দাম, স্টক, সাইজ, কালার ও ছবির লিংকসহ একটি CSV আপলোড করলেই পুরো ক্যাটালগ তৈরি হয়ে যায়।' },
    { q: 'Facebook কানেক্ট করতে কি টেকনিক্যাল জ্ঞান লাগে?', a: 'না। Settings থেকে আপনার Page কানেক্ট করবেন। সাধারণ মানুষের জন্য বড় পরিসরে চালানোর আগে শুধু Meta অ্যাপ রিভিউ লাগে।' }
  ],
  contact: {
    title: 'ডেমো রিকোয়েস্ট করুন', text: 'আপনার পেজ সম্পর্কে জানান, আমরা আপনার নিজের প্রোডাক্ট দিয়েই QareebAI দেখিয়ে দেব।',
    name: 'আপনার নাম', phone: 'মোবাইল নম্বর', page: 'Facebook Page / ব্যবসার নাম', msg: 'কী অটোমেট করতে চান?',
    send: 'WhatsApp-এ পাঠান', hint: 'এতে আপনার তথ্যসহ WhatsApp খুলবে।',
    defaultMsg: 'আমি QareebAI-এর একটি ডেমো দেখতে চাই।', waIntro: 'ডেমো রিকোয়েস্ট'
  },
  footer: 'Your Business. Your AI. Your Growth.'
};

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
  <div class="bg-slate-50 text-slate-900 min-h-screen scroll-smooth">
    <!-- Header -->
    <header class="sticky top-0 z-40 backdrop-blur bg-white/90 border-b border-slate-200/80">
      <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 h-16 flex items-center justify-between gap-4">
        <a href="#top" class="flex items-center gap-2.5">
          <img src="qareebai-logo.jpg" alt="QareebAI" class="h-10 w-10 rounded-xl object-cover border border-slate-200 bg-white shadow-xs" />
          <span class="font-bold leading-tight text-slate-900">QareebAI<small class="block text-[10px] font-medium text-slate-500">F-Commerce Automation</small></span>
        </a>
        <nav class="hidden lg:flex items-center gap-6 text-sm font-medium text-slate-600">
          <a href="#features" class="hover:text-blue-600 transition">{{ c().nav.features }}</a>
          <a href="#how" class="hover:text-blue-600 transition">{{ c().nav.how }}</a>
          <a href="#pricing" class="hover:text-blue-600 transition">{{ c().nav.pricing }}</a>
          <a href="#faq" class="hover:text-blue-600 transition">{{ c().nav.faq }}</a>
          <a href="#contact" class="hover:text-blue-600 transition">{{ c().nav.contact }}</a>
        </nav>
        <div class="flex items-center gap-2">
          <div class="flex rounded-xl border border-slate-200 bg-slate-100/70 p-0.5 text-xs font-semibold">
            <button (click)="lang.set('en')" class="px-2.5 py-1 rounded-lg cursor-pointer transition" [class]="lang()==='en' ? 'bg-[#0B1938] text-white shadow-xs' : 'text-slate-600'">EN</button>
            <button (click)="lang.set('bn')" class="px-2.5 py-1 rounded-lg cursor-pointer transition" [class]="lang()==='bn' ? 'bg-[#0B1938] text-white shadow-xs' : 'text-slate-600'">বাংলা</button>
          </div>
          @if (auth.isAuthenticated()) {
            <a routerLink="/dashboard" class="px-3.5 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs transition">{{ c().nav.dashboard }}</a>
          } @else {
            <a routerLink="/login" class="px-3.5 py-2 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white text-sm font-semibold shadow-xs transition">{{ c().nav.signIn }} ↗</a>
          }
        </div>
      </div>
    </header>

    <main id="top">
      <!-- Hero -->
      <section class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 pt-10 pb-10 lg:pt-20 grid lg:grid-cols-2 gap-10 items-center">
        <div>
          <p class="inline-flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-blue-700 bg-blue-50 border border-blue-200/80 px-3 py-1 rounded-full">
            <span class="h-2 w-2 rounded-full bg-cyan-500"></span>{{ c().hero.eyebrow }}
          </p>
          <h1 class="mt-4 text-3xl sm:text-5xl font-extrabold leading-[1.1] tracking-tight text-slate-900">
            {{ c().hero.title }}<br><em class="not-italic bg-gradient-to-r from-blue-600 to-cyan-600 bg-clip-text text-transparent">{{ c().hero.titleEm }}</em>
          </h1>
          <p class="mt-5 text-base sm:text-lg text-slate-600 leading-relaxed max-w-xl">{{ c().hero.lead }}</p>
          <div class="mt-7 flex flex-wrap gap-3">
            <a href="#contact" class="px-5 py-3 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white font-semibold shadow-sm transition">+ {{ c().hero.cta }}</a>
            <a href="#how" class="px-5 py-3 rounded-xl border border-slate-300 bg-white hover:bg-slate-50 text-slate-700 font-semibold transition">▶ {{ c().hero.cta2 }}</a>
          </div>
          <p class="mt-4 text-sm"><a href="#pricing" class="text-blue-600 hover:text-blue-700 font-semibold underline underline-offset-4">{{ c().hero.priceNote }}</a></p>
          <div class="mt-6 flex flex-wrap gap-2">
            @for (t of c().trust; track t) {
              <span class="px-3 py-1 rounded-full bg-blue-50 border border-blue-100 text-blue-800 text-xs font-semibold">{{ t }}</span>
            }
          </div>
        </div>

        <!-- Messenger mock -->
        <div class="relative">
          <div class="absolute -inset-4 bg-gradient-to-br from-blue-400/25 via-cyan-400/20 to-transparent rounded-[2rem] blur-2xl"></div>
          <div class="relative bg-white rounded-3xl border border-slate-200/80 shadow-xl overflow-hidden max-w-md mx-auto">
            <div class="px-5 py-3.5 bg-[#0B1938] text-white flex items-center gap-3">
              <span class="h-9 w-9 rounded-full bg-gradient-to-br from-blue-500 to-cyan-400 text-white font-bold flex items-center justify-center shadow-xs">D</span>
              <div class="text-sm"><div class="font-semibold">Dhaka Style House</div><div class="text-[11px] text-cyan-300">● Messenger</div></div>
            </div>
            <div class="p-5 space-y-3 bg-slate-50">
              <div class="flex"><div class="max-w-[80%] rounded-2xl rounded-tl-sm bg-white border border-slate-200 px-4 py-2.5 text-sm text-slate-800 shadow-xs">{{ c().chat.customer }}</div></div>
              <div class="text-[11px] text-slate-500 flex items-center gap-1.5 pl-1"><span class="h-1.5 w-1.5 rounded-full bg-cyan-500 animate-pulse"></span>{{ c().chat.typing }}</div>
              <div class="flex justify-end"><div class="max-w-[85%] rounded-2xl rounded-tr-sm bg-gradient-to-r from-blue-600 to-cyan-600 text-white px-4 py-2.5 text-sm leading-relaxed shadow-xs">{{ c().chat.ai }}</div></div>
              <div class="flex justify-end">
                <div class="w-56 rounded-2xl overflow-hidden border border-slate-200 bg-white shadow-sm">
                  <div class="h-28 bg-gradient-to-br from-slate-900 to-slate-700 flex items-center justify-center text-5xl">👕</div>
                  <div class="p-3">
                    <div class="font-semibold text-sm text-slate-900">{{ c().chat.product }}</div>
                    <div class="text-xs text-slate-500">{{ c().chat.price }} · {{ c().chat.stock }}</div>
                    <div class="mt-2 text-center text-xs font-semibold text-blue-600 border border-blue-200 bg-blue-50/50 rounded-lg py-1.5">{{ c().chat.order }}</div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- Banner -->
      <section class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-8">
        <div class="rounded-3xl bg-gradient-to-br from-[#0B1938] via-[#102552] to-blue-900 text-white p-6 sm:p-8 lg:p-12 grid lg:grid-cols-5 gap-8 items-center shadow-lg">
          <div class="lg:col-span-3">
            <h2 class="text-2xl lg:text-3xl font-bold leading-snug">{{ c().bannerTitle }}</h2>
            <p class="mt-3 text-blue-100 leading-relaxed">{{ c().bannerText }}</p>
          </div>
          <ol class="lg:col-span-2 grid grid-cols-1 sm:grid-cols-2 gap-3">
            @for (s of c().steps; track s.title; let i = $index) {
              <li class="rounded-2xl bg-white/10 border border-white/15 p-4 backdrop-blur-xs">
                <span class="h-7 w-7 rounded-full bg-cyan-400 text-[#0B1938] text-sm font-bold flex items-center justify-center">{{ i + 1 }}</span>
                <div class="mt-2 text-sm font-semibold">{{ s.title }}</div>
              </li>
            }
          </ol>
        </div>
      </section>

      <!-- Features -->
      <section id="features" class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-14">
        <div class="max-w-2xl">
          <p class="text-xs font-bold uppercase tracking-wider text-blue-600">{{ c().featuresEyebrow }}</p>
          <h2 class="mt-2 text-2xl sm:text-3xl font-extrabold tracking-tight text-slate-900">{{ c().featuresTitle }}</h2>
        </div>
        <div class="mt-8 grid sm:grid-cols-2 lg:grid-cols-3 gap-5">
          @for (f of c().features; track f.title) {
            <article class="rounded-2xl bg-white border border-slate-200/80 p-6 shadow-xs hover:shadow-md hover:border-blue-200 hover:-translate-y-0.5 transition">
              <div class="h-11 w-11 rounded-xl bg-blue-50 border border-blue-100 flex items-center justify-center text-2xl">{{ f.icon }}</div>
              <h3 class="mt-4 font-bold text-lg text-slate-900">{{ f.title }}</h3>
              <p class="mt-2 text-sm text-slate-600 leading-relaxed">{{ f.text }}</p>
            </article>
          }
        </div>
      </section>

      <!-- How it works -->
      <section id="how" class="bg-white border-y border-slate-200/80">
        <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-14">
          <p class="text-xs font-bold uppercase tracking-wider text-blue-600">{{ c().howEyebrow }}</p>
          <h2 class="mt-2 text-2xl sm:text-3xl font-extrabold tracking-tight text-slate-900">{{ c().howTitle }}</h2>
          <div class="mt-8 grid sm:grid-cols-2 lg:grid-cols-4 gap-5">
            @for (s of c().steps; track s.title; let i = $index) {
              <div class="relative rounded-2xl bg-slate-50 border border-slate-200/80 p-6">
                <span class="text-5xl font-extrabold text-blue-200">{{ i + 1 }}</span>
                <h3 class="mt-2 font-bold text-slate-900">{{ s.title }}</h3>
                <p class="mt-2 text-sm text-slate-600 leading-relaxed">{{ s.text }}</p>
              </div>
            }
          </div>
        </div>
      </section>

      <!-- Pricing -->
      <section id="pricing" class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-14">
        <div class="max-w-2xl">
          <h2 class="text-2xl sm:text-3xl font-extrabold tracking-tight text-slate-900">{{ c().pricingTitle }}</h2>
          <p class="mt-2 text-slate-600">{{ c().pricingText }}</p>
        </div>
        <div class="mt-8 grid sm:grid-cols-2 lg:grid-cols-4 gap-5">
          @for (p of c().plans; track p.name) {
            <article class="rounded-2xl p-6 flex flex-col border transition"
              [class]="p.highlight ? 'bg-[#0B1938] text-white border-blue-500 shadow-xl lg:-translate-y-2' : 'bg-white border-slate-200/80 shadow-xs'">
              <div class="flex items-center justify-between gap-2">
                <h3 class="font-bold text-lg">{{ p.name }}</h3>
                @if (p.highlight) { <span class="text-[10px] font-bold uppercase px-2.5 py-0.5 rounded-full bg-cyan-400 text-[#0B1938]">Popular</span> }
              </div>
              <p class="mt-1 text-xs" [class]="p.highlight ? 'text-blue-200' : 'text-slate-500'">{{ p.tagline }}</p>
              <p class="mt-4 text-4xl font-extrabold">{{ p.price }}<small class="text-sm font-medium opacity-70"> {{ p.unit }}</small></p>
              <ul class="mt-5 space-y-2 text-sm flex-1">
                @for (it of p.items; track it) {
                  <li class="flex gap-2"><span [class]="p.highlight ? 'text-cyan-400' : 'text-blue-600'">✓</span>{{ it }}</li>
                }
              </ul>
              <a href="#contact" class="mt-6 text-center py-2.5 rounded-xl text-sm font-semibold transition"
                [class]="p.highlight ? 'bg-gradient-to-r from-blue-500 to-cyan-500 text-white hover:from-blue-600 hover:to-cyan-600' : 'bg-[#0B1938] text-white hover:bg-blue-900'">{{ p.cta }}</a>
            </article>
          }
        </div>
        <p class="mt-4 text-xs text-slate-500">{{ c().pricingNote }}</p>
      </section>

      <!-- About -->
      <section class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 pb-14">
        <div class="rounded-3xl bg-white border border-slate-200/80 shadow-xs p-6 sm:p-8 lg:p-10">
          <h2 class="text-2xl font-extrabold text-slate-900">{{ c().aboutTitle }}</h2>
          <p class="mt-2 text-slate-600 max-w-3xl leading-relaxed">{{ c().aboutText }}</p>
          <div class="mt-6 grid md:grid-cols-3 gap-5">
            @for (a of c().about; track a.title) {
              <div class="rounded-2xl bg-slate-50 border border-slate-200/80 p-5">
                <div class="text-2xl">{{ a.icon }}</div>
                <h3 class="mt-2 font-bold text-slate-900">{{ a.title }}</h3>
                <p class="mt-1 text-sm text-slate-600">{{ a.text }}</p>
              </div>
            }
          </div>
        </div>
      </section>

      <!-- FAQ -->
      <section id="faq" class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 pb-14">
        <h2 class="text-2xl sm:text-3xl font-extrabold tracking-tight text-center text-slate-900">{{ c().faqTitle }}</h2>
        <div class="mt-8 space-y-3">
          @for (f of c().faqs; track f.q; let i = $index) {
            <div class="rounded-2xl bg-white border border-slate-200/80 shadow-xs overflow-hidden">
              <button (click)="toggleFaq(i)" class="w-full flex items-center justify-between gap-4 text-left px-5 py-4 font-semibold text-slate-900 cursor-pointer hover:bg-slate-50/70 transition">
                <span>{{ f.q }}</span>
                <span class="text-blue-600 text-xl leading-none">{{ openFaq() === i ? '−' : '+' }}</span>
              </button>
              @if (openFaq() === i) {
                <div class="px-5 pb-4 text-sm text-slate-600 leading-relaxed">{{ f.a }}</div>
              }
            </div>
          }
        </div>
      </section>

      <!-- Contact -->
      <section id="contact" class="bg-gradient-to-br from-[#0B1938] to-blue-950 text-white">
        <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-14 grid lg:grid-cols-2 gap-10 items-start">
          <div>
            <h2 class="text-2xl sm:text-3xl font-extrabold tracking-tight">{{ c().contact.title }}</h2>
            <p class="mt-3 text-blue-100 leading-relaxed">{{ c().contact.text }}</p>
            <ul class="mt-6 space-y-2 text-sm text-blue-100">
              @for (t of c().trust; track t) { <li><span class="text-cyan-400">✓</span> {{ t }}</li> }
            </ul>
          </div>
          <form (ngSubmit)="sendWhatsApp()" class="rounded-2xl bg-white text-slate-900 p-6 space-y-3 shadow-xl">
            <div class="grid sm:grid-cols-2 gap-3">
              <div>
                <label class="text-xs font-semibold text-slate-700">{{ c().contact.name }}</label>
                <input [(ngModel)]="form.name" name="name" required class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
              </div>
              <div>
                <label class="text-xs font-semibold text-slate-700">{{ c().contact.phone }}</label>
                <input [(ngModel)]="form.phone" name="phone" required class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
              </div>
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">{{ c().contact.page }}</label>
              <input [(ngModel)]="form.page" name="page" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500" />
            </div>
            <div>
              <label class="text-xs font-semibold text-slate-700">{{ c().contact.msg }}</label>
              <textarea [(ngModel)]="form.msg" name="msg" rows="3" class="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-blue-500/30 focus:border-blue-500"></textarea>
            </div>
            <button type="submit" class="w-full py-3 rounded-xl bg-gradient-to-r from-blue-600 to-cyan-600 hover:from-blue-700 hover:to-cyan-700 text-white font-semibold shadow-sm cursor-pointer transition">{{ c().contact.send }} ↗</button>
            <p class="text-[11px] text-slate-500 text-center">{{ c().contact.hint }}</p>
          </form>
        </div>
      </section>
    </main>

    <footer class="bg-[#060F24] text-slate-400 text-sm">
      <div class="w-full px-4 sm:px-8 lg:px-12 xl:px-16 py-6 flex flex-wrap items-center justify-between gap-3">
        <span>© {{ year }} QareebAI · {{ c().footer }}</span>
        <span class="flex flex-wrap gap-4">
          <a href="#features" class="hover:text-white transition">{{ c().nav.features }}</a>
          <a href="#pricing" class="hover:text-white transition">{{ c().nav.pricing }}</a>
          <a routerLink="/privacy-policy" class="hover:text-white transition">Privacy Policy</a>
          <a routerLink="/terms" class="hover:text-white transition">Terms</a>
          <a routerLink="/data-deletion" class="hover:text-white transition">Data Deletion</a>
          <a routerLink="/login" class="hover:text-white transition">{{ c().nav.signIn }}</a>
        </span>
      </div>
    </footer>
  </div>
  `
})
export class LandingComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly year = new Date().getFullYear();

  lang = signal<Lang>(this.detectLang());
  openFaq = signal<number | null>(0);
  livePlans = signal<SubscriptionPlanDto[]>([]);

  c = computed<Content>(() => {
    const base = this.lang() === 'bn' ? BN : EN;
    const remote = this.livePlans();
    if (remote.length === 0) return base;

    const unit = this.lang() === 'bn' ? '/ মাস' : '/ month';
    const ctaPrefix = this.lang() === 'bn' ? 'শুরু করুন — ' : 'Choose ';
    const minPrice = Math.min(...remote.map((p) => p.monthlyPriceBdt));
    const priceNote = this.lang() === 'bn'
      ? `প্ল্যান শুরু মাত্র ৳${minPrice.toLocaleString('en-US')} / মাস`
      : `Plans start at ৳${minPrice.toLocaleString('en-US')} / month`;

    return {
      ...base,
      hero: { ...base.hero, priceNote },
      plans: remote.map((p) => ({
        name: p.name,
        price: `৳${p.monthlyPriceBdt.toLocaleString('en-US')}`,
        unit,
        tagline: p.tagline || p.name,
        items: p.features?.length ? p.features : [
          `${p.maxChannels} Facebook Page(s)`,
          `${p.maxTeamMembers} team member(s)`,
          `Up to ${p.maxProducts.toLocaleString('en-US')} products`,
          `${p.maxAiCredits.toLocaleString('en-US')} AI credits / month`
        ],
        highlight: p.isPopular,
        cta: `${ctaPrefix}${p.name}`
      }))
    };
  });

  form = { name: '', phone: '', page: '', msg: '' };

  ngOnInit(): void {
    this.api.getPublicPlans().subscribe({
      next: (plans) => {
        if (plans && plans.length > 0) this.livePlans.set(plans);
      },
      error: () => { /* keep static fallback */ }
    });
  }

  toggleFaq(i: number) {
    this.openFaq.set(this.openFaq() === i ? null : i);
  }

  sendWhatsApp() {
    const t = this.c().contact;
    const text = [
      `${t.waIntro} — QareebAI`,
      `${t.name}: ${this.form.name}`,
      `${t.phone}: ${this.form.phone}`,
      this.form.page ? `${t.page}: ${this.form.page}` : '',
      this.form.msg || t.defaultMsg
    ].filter(Boolean).join('\n');
    window.open(`https://wa.me/${WHATSAPP_NUMBER}?text=${encodeURIComponent(text)}`, '_blank');
  }

  private detectLang(): Lang {
    const q = new URLSearchParams(window.location.search).get('lang');
    if (q === 'bn' || q === 'en') return q;
    return (navigator.language || '').toLowerCase().startsWith('bn') ? 'bn' : 'en';
  }
}
