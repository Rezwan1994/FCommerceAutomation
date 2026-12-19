import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
  AiAgent,
  AiTestResponse,
  AnalyticsOverview,
  BrandProfile,
  ConnectedChannel,
  ContentPost,
  ConversationDetail,
  ConversationListItem,
  ConversationNoteDto,
  GeneratedMarketingContent,
  KnowledgeSource,
  Lead,
  MessageDto,
  MetaPendingSelection,
  OrderDto,
  Product,
  ProductVariant,
  SubscriptionPlanDto,
  AdminTenantSummaryDto,
  WorkspaceMember,
  WorkspaceSummary
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/v1';

  // Analytics
  getAnalyticsOverview() {
    return this.http.get<AnalyticsOverview>(`${this.base}/analytics/overview`);
  }

  // Workspaces & Team
  getWorkspaces() {
    return this.http.get<WorkspaceSummary[]>(`${this.base}/workspaces`);
  }
  createWorkspace(payload: { name: string; businessType: string; defaultLanguage: string; currency: string; timeZone: string }) {
    return this.http.post<WorkspaceSummary>(`${this.base}/workspaces`, payload);
  }
  updateActiveWorkspace(payload: { name: string; businessType: string; defaultLanguage: string; currency: string; timeZone: string }) {
    return this.http.put<WorkspaceSummary>(`${this.base}/workspaces/active`, payload);
  }
  getMembers() {
    return this.http.get<WorkspaceMember[]>(`${this.base}/workspaces/members`);
  }
  inviteMember(payload: { email: string; fullName: string; roleName: string }) {
    return this.http.post<WorkspaceMember>(`${this.base}/workspaces/members`, payload);
  }
  updateMemberRole(memberId: string, roleName: string) {
    return this.http.put<WorkspaceMember>(`${this.base}/workspaces/members/${memberId}/role`, { roleName });
  }

  // Integrations
  getChannels() {
    return this.http.get<ConnectedChannel[]>(`${this.base}/integrations/channels`);
  }
  getMetaConnectUrl() {
    return this.http.get<{ authorizationUrl: string; state: string }>(`${this.base}/integrations/meta/connect`);
  }
  getPendingMetaSelection(selectionKey: string) {
    return this.http.get<MetaPendingSelection>(`${this.base}/integrations/meta/pending/${selectionKey}`);
  }
  completeMetaSelection(selectionKey: string, pageIds: string[]) {
    return this.http.post<ConnectedChannel[]>(`${this.base}/integrations/meta/complete-selection`, { selectionKey, pageIds });
  }
  connectMetaPage(payload: { externalPageId: string; pageName: string; accessToken: string; subscribeWebhook: boolean }) {
    return this.http.post<ConnectedChannel>(`${this.base}/integrations/channels/meta`, payload);
  }
  disconnectChannel(id: string) {
    return this.http.delete<void>(`${this.base}/integrations/channels/${id}`);
  }
  simulateIncomingMessage(payload: { connectedChannelId: string; senderExternalId: string; senderName: string; messageText: string }) {
    return this.http.post<{ accepted: boolean; webhookEventId: string }>(`${this.base}/integrations/meta/simulate-message`, payload);
  }

  // Inbox
  getConversations(search?: string, status?: string, filter?: string) {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);
    if (filter) params = params.set('filter', filter);
    return this.http.get<ConversationListItem[]>(`${this.base}/conversations`, { params });
  }
  getConversationDetail(id: string) {
    return this.http.get<ConversationDetail>(`${this.base}/conversations/${id}`);
  }
  sendMessage(id: string, content: string) {
    return this.http.post<MessageDto>(`${this.base}/conversations/${id}/messages`, { content });
  }
  pauseAi(id: string) {
    return this.http.post<ConversationListItem>(`${this.base}/conversations/${id}/pause-ai`, {});
  }
  resumeAi(id: string) {
    return this.http.post<ConversationListItem>(`${this.base}/conversations/${id}/resume-ai`, {});
  }
  assignConversation(id: string, assignedToUserId: string) {
    return this.http.post<ConversationListItem>(`${this.base}/conversations/${id}/assign`, { assignedToUserId });
  }
  updateConversationStatus(id: string, status: string) {
    return this.http.put<ConversationListItem>(`${this.base}/conversations/${id}/status`, { status });
  }
  addNote(id: string, note: string) {
    return this.http.post<ConversationNoteDto>(`${this.base}/conversations/${id}/notes`, { note });
  }
  getAiSuggestion(id: string) {
    return this.http.post<AiTestResponse>(`${this.base}/conversations/${id}/ai-suggest`, {});
  }

  // AI Agents & Knowledge
  getAiAgents() {
    return this.http.get<AiAgent[]>(`${this.base}/ai/agents`);
  }
  updateAiAgent(id: string, payload: Partial<AiAgent>) {
    return this.http.put<AiAgent>(`${this.base}/ai/agents/${id}`, payload);
  }
  testAiAgent(id: string, message: string) {
    return this.http.post<AiTestResponse>(`${this.base}/ai/agents/${id}/test`, { message });
  }
  getKnowledgeSources() {
    return this.http.get<KnowledgeSource[]>(`${this.base}/ai/knowledge`);
  }
  createKnowledgeSource(payload: { name: string; sourceType: string; content: string; sourceUrl?: string }) {
    return this.http.post<KnowledgeSource>(`${this.base}/ai/knowledge`, payload);
  }
  deleteKnowledgeSource(id: string) {
    return this.http.delete<void>(`${this.base}/ai/knowledge/${id}`);
  }

  // Products & Inventory
  getProducts(search?: string) {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    return this.http.get<Product[]>(`${this.base}/products`, { params });
  }
  createProduct(payload: any) {
    return this.http.post<Product>(`${this.base}/products`, payload);
  }
  updateProduct(id: string, payload: any) {
    return this.http.put<Product>(`${this.base}/products/${id}`, payload);
  }
  uploadProductImage(file: File) {
    const fd = new FormData();
    fd.append('file', file);
    return this.http.post<{ imageUrl: string }>(`${this.base}/products/upload-image`, fd);
  }
  deleteProduct(id: string) {
    return this.http.delete<void>(`${this.base}/products/${id}`);
  }
  adjustInventory(payload: { productVariantId: string; quantityDelta: number; transactionType: string; notes?: string }) {
    return this.http.post<ProductVariant>(`${this.base}/products/inventory/adjust`, payload);
  }
  importProductsCsv(csvContent: string) {
    return this.http.post<{ importedProducts: number; importedVariants: number; errors: string[] }>(`${this.base}/products/import`, { csvContent });
  }

  // Leads & Orders
  getLeads(status?: string) {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<Lead[]>(`${this.base}/leads`, { params });
  }
  createLead(payload: any) {
    return this.http.post<Lead>(`${this.base}/leads`, payload);
  }
  updateLeadStatus(id: string, status: string, notes?: string) {
    return this.http.put<Lead>(`${this.base}/leads/${id}/status`, { status, notes });
  }
  getOrders(status?: string) {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<OrderDto[]>(`${this.base}/orders`, { params });
  }
  createOrder(payload: any) {
    return this.http.post<OrderDto>(`${this.base}/orders`, payload);
  }
  updateOrderStatus(id: string, status: string, paymentStatus?: string, paymentReference?: string) {
    return this.http.put<OrderDto>(`${this.base}/orders/${id}/status`, { status, paymentStatus, paymentReference });
  }

  // Marketing & Publishing
  getBrandProfile() {
    return this.http.get<BrandProfile>(`${this.base}/marketing/brand-profile`);
  }
  saveBrandProfile(payload: Partial<BrandProfile>) {
    return this.http.put<BrandProfile>(`${this.base}/marketing/brand-profile`, payload);
  }
  generateMarketingContent(payload: any) {
    return this.http.post<GeneratedMarketingContent>(`${this.base}/marketing/generate`, payload);
  }
  getContentPosts(status?: string) {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<ContentPost[]>(`${this.base}/marketing/posts`, { params });
  }
  createContentPost(payload: any) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts`, payload);
  }
  submitPostForApproval(id: string) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts/${id}/submit-approval`, {});
  }
  approvePost(id: string, approve: boolean, comments?: string) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts/${id}/approve`, { approve, comments });
  }
  schedulePost(id: string, connectedChannelId: string, scheduledAt: string) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts/${id}/schedule`, { connectedChannelId, scheduledAt });
  }
  cancelPost(id: string) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts/${id}/cancel`, {});
  }
  retryPost(id: string) {
    return this.http.post<ContentPost>(`${this.base}/marketing/posts/${id}/retry`, {});
  }

  // Public & Super Admin (Pricing & Tenant Restrictions)
  getPublicPlans() {
    return this.http.get<SubscriptionPlanDto[]>(`${this.base}/public/plans`);
  }
  getAdminPlans() {
    return this.http.get<SubscriptionPlanDto[]>(`${this.base}/admin/plans`);
  }
  createPlan(payload: any) {
    return this.http.post<SubscriptionPlanDto>(`${this.base}/admin/plans`, payload);
  }
  updatePlan(id: string, payload: any) {
    return this.http.put<SubscriptionPlanDto>(`${this.base}/admin/plans/${id}`, payload);
  }
  getAdminTenants() {
    return this.http.get<AdminTenantSummaryDto[]>(`${this.base}/admin/tenants`);
  }
  updateTenantSubscription(tenantId: string, payload: { subscriptionPlanId: string; status: string; extendDays?: number | null; isTenantActive: boolean }) {
    return this.http.put<AdminTenantSummaryDto>(`${this.base}/admin/tenants/${tenantId}/subscription`, payload);
  }
}
