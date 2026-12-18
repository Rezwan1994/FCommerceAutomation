-- PostgreSQL Row-Level Security (RLS) defense-in-depth script for BizPilot AI
-- Apply after EF Core migrations. Application sets `SET LOCAL app.current_tenant_id = '<tenant-uuid>'` per transaction.

DO $$
DECLARE
    tbl TEXT;
    tenant_tables TEXT[] := ARRAY[
        'tenant_members',
        'connected_channels',
        'webhook_events',
        'customers',
        'customer_identities',
        'conversations',
        'messages',
        'conversation_notes',
        'conversation_assignments',
        'ai_agents',
        'ai_agent_tools',
        'knowledge_sources',
        'knowledge_chunks',
        'ai_usage_logs',
        'ai_agent_memories',
        'product_categories',
        'products',
        'product_variants',
        'inventories',
        'inventory_transactions',
        'leads',
        'orders',
        'order_items',
        'brand_profiles',
        'marketing_campaigns',
        'content_posts',
        'content_approvals',
        'scheduled_posts',
        'automation_rules',
        'tenant_subscriptions',
        'usage_records',
        'audit_logs'
    ];
BEGIN
    FOREACH tbl IN ARRAY tenant_tables
    LOOP
        IF EXISTS (
            SELECT 1 FROM information_schema.tables
            WHERE table_schema = 'public' AND table_name = tbl
        ) THEN
            EXECUTE format('ALTER TABLE public.%I ENABLE ROW LEVEL SECURITY;', tbl);
            EXECUTE format('DROP POLICY IF EXISTS tenant_isolation_policy ON public.%I;', tbl);
            EXECUTE format($pol$
                CREATE POLICY tenant_isolation_policy ON public.%I
                USING (
                    current_setting('app.bypass_rls', true) = 'on'
                    OR tenant_id IS NULL
                    OR tenant_id::text = current_setting('app.current_tenant_id', true)
                )
                WITH CHECK (
                    current_setting('app.bypass_rls', true) = 'on'
                    OR tenant_id IS NULL
                    OR tenant_id::text = current_setting('app.current_tenant_id', true)
                );
            $pol$, tbl);
        END IF;
    END LOOP;
END
$$;
