export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  isEmailVerified: boolean;
  isPlatformSuperAdmin: boolean;
}

export interface WorkspaceSummary {
  id: string;
  name: string;
  slug: string;
  businessType: string;
  defaultLanguage: string;
  currency: string;
  timeZone: string;
  role: string;
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserProfile;
  activeWorkspace: WorkspaceSummary;
  workspaces: WorkspaceSummary[];
}

export interface WorkspaceMember {
  memberId: string;
  userId: string;
  fullName: string;
  email: string;
  roleName: string;
  status: string;
  joinedAt: string;
}

export interface ConnectedChannel {
  id: string;
  channelType: string;
  externalAccountId: string;
  accountName: string;
  connectionStatus: string;
  webhookSubscribed: boolean;
  connectedAt: string;
  disconnectedAt?: string;
}

export interface MetaSelectablePage {
  pageId: string;
  name: string;
  alreadyConnectedHere: boolean;
}

export interface MetaPendingSelection {
  selectionKey: string;
  maxChannels: number;
  currentlyConnected: number;
  pages: MetaSelectablePage[];
}

export interface CustomerSummary {
  id: string;
  displayName: string;
  phoneNumber?: string;
  email?: string;
  district?: string;
  area?: string;
  labels: string[];
}

export interface ConversationListItem {
  id: string;
  connectedChannelId: string;
  channelName: string;
  customer: CustomerSummary;
  status: string;
  handlingMode: string;
  assignedToUserId?: string;
  assignedToName?: string;
  unreadCount: number;
  lastMessagePreview?: string;
  lastMessageAt: string;
}

export interface MessageDto {
  id: string;
  conversationId: string;
  externalMessageId?: string;
  direction: string;
  messageType: string;
  content: string;
  attachmentUrl?: string;
  deliveryStatus: string;
  senderType: string;
  senderUserId?: string;
  createdAt: string;
}

export interface ConversationNoteDto {
  id: string;
  conversationId: string;
  userId: string;
  authorName: string;
  note: string;
  createdAt: string;
}

export interface ConversationDetail {
  summary: ConversationListItem;
  messages: MessageDto[];
  notes: ConversationNoteDto[];
  recentOrders: OrderDto[];
}

export interface AiAgent {
  id: string;
  name: string;
  systemPrompt: string;
  language: string;
  tone: string;
  isEnabled: boolean;
  humanHandoffEnabled: boolean;
  confidenceThreshold: number;
  enabledTools: string[];
  createdAt: string;
}

export interface AiAttachment {
  title: string;
  imageUrl: string;
}

export interface AiTestResponse {
  reply: string;
  escalatedToHuman: boolean;
  toolsInvoked: string[];
  knowledgeSourcesUsed: string[];
  provider: string;
  model: string;
  inputTokens: number;
  outputTokens: number;
  attachments?: AiAttachment[];
}

export interface KnowledgeSource {
  id: string;
  name: string;
  sourceType: string;
  processingStatus: string;
  chunkCount: number;
  sourceUrl?: string;
  createdAt: string;
}

export interface ProductVariant {
  id: string;
  sku: string;
  size?: string;
  color?: string;
  priceOverride?: number;
  availableQuantity: number;
  reservedQuantity: number;
  lowStockThreshold: number;
  isLowStock: boolean;
  isActive: boolean;
}

export interface Product {
  id: string;
  categoryId?: string;
  categoryName?: string;
  name: string;
  description: string;
  sku: string;
  price: number;
  discountPrice?: number;
  imageUrl?: string;
  isActive: boolean;
  totalAvailableStock: number;
  variants: ProductVariant[];
  createdAt: string;
}

export interface Lead {
  id: string;
  customerId: string;
  customerName: string;
  customerPhone?: string;
  conversationId?: string;
  leadSource: string;
  status: string;
  interestedProductId?: string;
  interestedProductName?: string;
  assignedToUserId?: string;
  notes?: string;
  followUpAt?: string;
  createdAt: string;
}

export interface OrderItem {
  id: string;
  productId: string;
  productVariantId?: string;
  productNameSnapshot: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface OrderDto {
  id: string;
  customerId: string;
  customerName: string;
  customerPhone?: string;
  orderNumber: string;
  status: string;
  subTotal: number;
  discountAmount: number;
  deliveryCharge: number;
  totalAmount: number;
  paymentMethod: string;
  paymentStatus: string;
  paymentReference?: string;
  shippingAddressJson: string;
  notes?: string;
  items: OrderItem[];
  createdAt: string;
}

export interface BrandProfile {
  id: string;
  businessName: string;
  industry: string;
  description: string;
  targetAudience: string;
  brandVoice: string;
  defaultLanguage: string;
  brandColors: string[];
  logoUrl?: string;
  contentGuidelines?: string;
}

export interface GeneratedMarketingContent {
  title: string;
  headline: string;
  banglaCaption: string;
  englishCaption: string;
  hashtags: string[];
  callToAction: string;
  imagePrompt: string;
  platform: string;
  provider: string;
  model: string;
}

export interface ContentPost {
  id: string;
  title: string;
  headline?: string;
  caption: string;
  callToAction?: string;
  hashtags: string[];
  imagePrompt?: string;
  creativeUrl?: string;
  platform: string;
  status: string;
  scheduledAt?: string;
  publishedAt?: string;
  externalPostId?: string;
  lastError?: string;
  createdAt: string;
}

export interface SubscriptionUsage {
  planName: string;
  monthlyPriceBdt: number;
  connectedChannelsUsed: number;
  maxChannels: number;
  teamMembersUsed: number;
  maxTeamMembers: number;
  productsUsed: number;
  maxProducts: number;
  aiCreditsUsed: number;
  maxAiCredits: number;
  status?: string;
  endDate?: string;
}

export interface AnalyticsOverview {
  totalConversations: number;
  openConversations: number;
  aiHandledConversations: number;
  humanHandledConversations: number;
  leadsGenerated: number;
  ordersCreated: number;
  totalOrderValueBdt: number;
  totalProducts: number;
  lowStockVariants: number;
  totalAiRequests: number;
  totalAiTokensUsed: number;
  estimatedAiCostUsd: number;
  marketingDrafts: number;
  publishedPosts: number;
  failedPublishingJobs: number;
  subscription: SubscriptionUsage;
}

export interface SubscriptionPlanDto {
  id: string;
  name: string;
  tagline: string;
  monthlyPriceBdt: number;
  maxChannels: number;
  maxTeamMembers: number;
  maxAiCredits: number;
  maxProducts: number;
  allowMarketingStudio: boolean;
  allowContentScheduling: boolean;
  features: string[];
  isPopular: boolean;
  displayOrder: number;
  isActive: boolean;
}

export interface AdminTenantSummaryDto {
  tenantId: string;
  name: string;
  slug: string;
  businessType: string;
  isActive: boolean;
  ownerEmail: string;
  subscriptionPlanId?: string;
  planName: string;
  subscriptionStatus: string;
  subscriptionEndDate?: string;
  connectedChannelsCount: number;
  productsCount: number;
  aiCreditsUsedThisMonth: number;
  createdAt: string;
}
