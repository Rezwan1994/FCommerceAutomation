using BizPilotAI.Application.Abstractions;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        BizPilotDbContext db,
        IMutableTenantContext tenantContext,
        IPasswordHasher passwordHasher,
        ISecretProtector secretProtector,
        bool seedDemoTenant = true,
        CancellationToken cancellationToken = default)
    {
        tenantContext.EnableBypass();

        // 1. Seed Permissions
        var permissionDefs = new (string Code, string Name, string Description)[]
        {
            (Permissions.WorkspaceManage, "Manage Workspace", "Manage workspace settings and branding"),
            (Permissions.TeamManage, "Manage Team", "Invite and manage workspace team members"),
            (Permissions.IntegrationsManage, "Manage Integrations", "Connect and configure Facebook Pages"),
            (Permissions.InboxRead, "Read Inbox", "View conversations and customer messages"),
            (Permissions.InboxReply, "Reply Inbox", "Send replies, notes, and pause/resume AI"),
            (Permissions.InboxAssign, "Assign Conversations", "Assign conversations to agents"),
            (Permissions.AiManage, "Manage AI Agents", "Configure AI agents and knowledge base"),
            (Permissions.CatalogRead, "Read Catalog", "View products and stock"),
            (Permissions.CatalogWrite, "Write Catalog", "Manage products, variants, and stock"),
            (Permissions.CrmManage, "Manage Leads", "Create and manage customer leads"),
            (Permissions.OrdersManage, "Manage Orders", "Create and manage customer orders"),
            (Permissions.MarketingCreate, "Create Marketing", "Generate AI content and manage drafts"),
            (Permissions.MarketingApprove, "Approve Marketing", "Approve or reject marketing posts"),
            (Permissions.MarketingPublish, "Publish Marketing", "Schedule and publish approved posts"),
            (Permissions.AnalyticsRead, "Read Analytics", "View workspace analytics and reports"),
            (Permissions.BillingManage, "Manage Billing", "Manage subscriptions and usage"),
            (Permissions.PlatformAdmin, "Platform Super Admin", "Manage all tenants and system config")
        };

        var existingPermCodes = await db.Permissions.Select(p => p.Code).ToListAsync(cancellationToken);
        foreach (var (code, name, desc) in permissionDefs)
        {
            if (!existingPermCodes.Contains(code))
            {
                db.Permissions.Add(new Permission { Code = code, Name = name, Description = desc });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        var allPerms = await db.Permissions.ToDictionaryAsync(p => p.Code, cancellationToken);

        // 2. Seed Roles & RolePermissions
        var rolePermMap = new Dictionary<string, string[]>
        {
            [SystemRoles.PlatformSuperAdmin] = allPerms.Keys.ToArray(),
            [SystemRoles.BusinessOwner] = new[]
            {
                Permissions.WorkspaceManage, Permissions.TeamManage, Permissions.IntegrationsManage,
                Permissions.InboxRead, Permissions.InboxReply, Permissions.InboxAssign,
                Permissions.AiManage, Permissions.CatalogRead, Permissions.CatalogWrite,
                Permissions.CrmManage, Permissions.OrdersManage, Permissions.MarketingCreate,
                Permissions.MarketingApprove, Permissions.MarketingPublish,
                Permissions.AnalyticsRead, Permissions.BillingManage
            },
            [SystemRoles.BusinessAdmin] = new[]
            {
                Permissions.WorkspaceManage, Permissions.TeamManage, Permissions.IntegrationsManage,
                Permissions.InboxRead, Permissions.InboxReply, Permissions.InboxAssign,
                Permissions.AiManage, Permissions.CatalogRead, Permissions.CatalogWrite,
                Permissions.CrmManage, Permissions.OrdersManage, Permissions.MarketingCreate,
                Permissions.MarketingApprove, Permissions.MarketingPublish, Permissions.AnalyticsRead
            },
            [SystemRoles.SalesAgent] = new[]
            {
                Permissions.InboxRead, Permissions.InboxReply,
                Permissions.CatalogRead, Permissions.CrmManage, Permissions.OrdersManage
            },
            [SystemRoles.SupportAgent] = new[]
            {
                Permissions.InboxRead, Permissions.InboxReply, Permissions.InboxAssign, Permissions.CatalogRead
            },
            [SystemRoles.MarketingManager] = new[]
            {
                Permissions.CatalogRead, Permissions.MarketingCreate, Permissions.MarketingPublish, Permissions.AnalyticsRead
            }
        };

        var existingRoles = await db.Roles.Include(r => r.RolePermissions).ToDictionaryAsync(r => r.Name, cancellationToken);
        foreach (var (roleName, permCodes) in rolePermMap)
        {
            if (!existingRoles.TryGetValue(roleName, out var role))
            {
                role = new Role { Name = roleName, IsSystemRole = true };
                db.Roles.Add(role);
                await db.SaveChangesAsync(cancellationToken);
                existingRoles[roleName] = role;
            }

            var currentPermIds = role.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
            foreach (var permCode in permCodes)
            {
                var perm = allPerms[permCode];
                if (!currentPermIds.Contains(perm.Id))
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                }
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // 3. Seed Subscription Plans (BDT pricing from PRD)
        if (!await db.SubscriptionPlans.AnyAsync(cancellationToken))
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan
                {
                    Name = "Starter",
                    Tagline = "For new F-commerce sellers",
                    MonthlyPriceBdt = 499m,
                    MaxChannels = 1,
                    MaxTeamMembers = 1,
                    MaxAiCredits = 500,
                    MaxProducts = 100,
                    AllowMarketingStudio = true,
                    AllowContentScheduling = false,
                    IsPopular = false,
                    DisplayOrder = 1,
                    FeaturesJson = "[\"1 Facebook Page\",\"1 team member\",\"Up to 100 products\",\"500 AI credits / month\",\"AI inbox & human handover\"]"
                },
                new SubscriptionPlan
                {
                    Name = "Growth",
                    Tagline = "For growing businesses",
                    MonthlyPriceBdt = 1499m,
                    MaxChannels = 2,
                    MaxTeamMembers = 3,
                    MaxAiCredits = 2500,
                    MaxProducts = 1000,
                    AllowMarketingStudio = true,
                    AllowContentScheduling = true,
                    IsPopular = true,
                    DisplayOrder = 2,
                    FeaturesJson = "[\"2 Facebook Pages\",\"3 team members\",\"Up to 1,000 products\",\"2,500 AI credits / month\",\"Full marketing studio & scheduling\"]"
                },
                new SubscriptionPlan
                {
                    Name = "Business",
                    Tagline = "For established stores",
                    MonthlyPriceBdt = 2999m,
                    MaxChannels = 5,
                    MaxTeamMembers = 10,
                    MaxAiCredits = 10000,
                    MaxProducts = 5000,
                    AllowMarketingStudio = true,
                    AllowContentScheduling = true,
                    IsPopular = false,
                    DisplayOrder = 3,
                    FeaturesJson = "[\"5 Facebook Pages\",\"10 team members\",\"Up to 5,000 products\",\"10,000 AI credits / month\",\"Advanced analytics & priority support\"]"
                },
                new SubscriptionPlan
                {
                    Name = "Agency",
                    Tagline = "For agencies and teams",
                    MonthlyPriceBdt = 5999m,
                    MaxChannels = 20,
                    MaxTeamMembers = 30,
                    MaxAiCredits = 50000,
                    MaxProducts = 25000,
                    AllowMarketingStudio = true,
                    AllowContentScheduling = true,
                    IsPopular = false,
                    DisplayOrder = 4,
                    FeaturesJson = "[\"20 Facebook Pages\",\"30 team members\",\"Up to 25,000 products\",\"50,000 AI credits / month\",\"Dedicated onboarding support\"]"
                }
            );
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Backfill display metadata on existing plans if migrating from initial schema
            var existingPlans = await db.SubscriptionPlans.ToListAsync(cancellationToken);
            var changed = false;
            foreach (var p in existingPlans.Where(x => x.FeaturesJson == "[]" || string.IsNullOrWhiteSpace(x.Tagline)))
            {
                changed = true;
                switch (p.Name)
                {
                    case "Starter":
                        p.Tagline = "For new F-commerce sellers";
                        p.DisplayOrder = 1;
                        p.AllowContentScheduling = false;
                        p.FeaturesJson = "[\"1 Facebook Page\",\"1 team member\",\"Up to 100 products\",\"500 AI credits / month\",\"AI inbox & human handover\"]";
                        break;
                    case "Growth":
                        p.Tagline = "For growing businesses";
                        p.DisplayOrder = 2;
                        p.IsPopular = true;
                        p.FeaturesJson = "[\"2 Facebook Pages\",\"3 team members\",\"Up to 1,000 products\",\"2,500 AI credits / month\",\"Full marketing studio & scheduling\"]";
                        break;
                    case "Business":
                        p.Tagline = "For established stores";
                        p.DisplayOrder = 3;
                        p.FeaturesJson = "[\"5 Facebook Pages\",\"10 team members\",\"Up to 5,000 products\",\"10,000 AI credits / month\",\"Advanced analytics & priority support\"]";
                        break;
                    case "Agency":
                        p.Tagline = "For agencies and teams";
                        p.DisplayOrder = 4;
                        p.FeaturesJson = "[\"20 Facebook Pages\",\"30 team members\",\"Up to 25,000 products\",\"50,000 AI credits / month\",\"Dedicated onboarding support\"]";
                        break;
                }
            }
            if (changed) await db.SaveChangesAsync(cancellationToken);
        }

        // 4. Seed Demo Bangladesh F-Commerce Workspace
        if (seedDemoTenant && !await db.Users.AnyAsync(u => u.NormalizedEmail == "OWNER@BIZPILOT.AI", cancellationToken))
        {
            var growthPlan = await db.SubscriptionPlans.FirstAsync(p => p.Name == "Growth", cancellationToken);
            var ownerRole = existingRoles[SystemRoles.BusinessOwner];

            var owner = new User
            {
                FullName = "Ariful Islam",
                Email = "owner@bizpilot.ai",
                NormalizedEmail = "OWNER@BIZPILOT.AI",
                PasswordHash = passwordHasher.Hash("Demo@12345"),
                IsEmailVerified = true,
                IsPlatformSuperAdmin = false
            };
            db.Users.Add(owner);

            var tenant = new Tenant
            {
                Name = "Dhaka Style House",
                Slug = "dhaka-style-house",
                BusinessType = "Clothing & Fashion",
                DefaultLanguage = "bn",
                Currency = "BDT",
                TimeZone = "Asia/Dhaka"
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(cancellationToken);

            tenantContext.SetSystemTenantScope(tenant.Id);

            db.TenantMembers.Add(new TenantMember
            {
                TenantId = tenant.Id,
                UserId = owner.Id,
                RoleId = ownerRole.Id,
                Status = TenantMemberStatus.Active
            });

            db.TenantSubscriptions.Add(new TenantSubscription
            {
                TenantId = tenant.Id,
                SubscriptionPlanId = growthPlan.Id,
                Status = SubscriptionStatus.Active,
                StartDate = DateTimeOffset.UtcNow
            });

            // Brand profile
            db.BrandProfiles.Add(new BrandProfile
            {
                TenantId = tenant.Id,
                BusinessName = "Dhaka Style House",
                Industry = "Clothing & Fashion",
                Description = "Premium casual & festive apparel for modern Bangladeshi shoppers with nationwide Cash on Delivery.",
                TargetAudience = "Young professionals and university students across Dhaka, Chattogram, and Sylhet (18-35).",
                BrandVoice = "Warm, polite, helpful Bangla-English bilingual tone",
                DefaultLanguage = "Both",
                BrandColorsJson = "[\"#0F766E\",\"#D97706\",\"#1E293B\"]",
                ContentGuidelines = "Always mention Cash on Delivery availability and Dhaka/outside Dhaka delivery charges clearly."
            });

            // Connected Facebook Page (Demo)
            var channel = new ConnectedChannel
            {
                TenantId = tenant.Id,
                ChannelType = ChannelType.FacebookMessenger,
                ExternalAccountId = "fb_page_dhaka_style_001",
                AccountName = "Dhaka Style House Official",
                ConnectionStatus = ConnectionStatus.Connected,
                WebhookSubscribed = true
            };
            db.ConnectedChannels.Add(channel);
            db.ChannelCredentials.Add(new ChannelCredential
            {
                ConnectedChannelId = channel.Id,
                EncryptedAccessToken = secretProtector.Encrypt("DEMO_PAGE_ACCESS_TOKEN_REPLACE_IN_META"),
                EncryptionKeyVersion = secretProtector.CurrentKeyVersion
            });

            // AI Agent & Tools
            var agent = new AiAgent
            {
                TenantId = tenant.Id,
                Name = "Dhaka Style Sales Assistant",
                SystemPrompt = "You are the AI Sales Assistant for Dhaka Style House, a Bangladeshi F-commerce fashion store. Answer politely in natural Bangla (or English if the customer writes in English). Always call product and inventory tools before quoting prices or availability. Never invent stock or prices. Delivery charge: ৳70 inside Dhaka, ৳130 outside Dhaka. Cash on Delivery, bKash, and Nagad accepted.",
                Language = "Both",
                Tone = "Friendly",
                IsEnabled = true,
                HumanHandoffEnabled = true,
                ConfidenceThreshold = 0.70m
            };
            db.AiAgents.Add(agent);

            string[] defaultTools =
            [
                "search_products",
                "get_product_details",
                "check_inventory",
                "get_order_status",
                "create_lead",
                "create_order",
                "assign_human_agent",
                "add_customer_note"
            ];
            foreach (var tool in defaultTools)
            {
                db.AiAgentTools.Add(new AiAgentTool
                {
                    TenantId = tenant.Id,
                    AiAgentId = agent.Id,
                    ToolCode = tool,
                    IsEnabled = true
                });
            }

            // Knowledge Base FAQ
            var faqSource = new KnowledgeSource
            {
                TenantId = tenant.Id,
                Name = "Store Delivery & Return Policy FAQ",
                SourceType = KnowledgeSourceType.Faq,
                RawContent = "Delivery Charge: Inside Dhaka ৳70 (24-48 hours), Outside Dhaka ৳130 (2-4 days via Steadfast/Pathao). Payment Methods: Cash on Delivery (COD), bKash Personal/Merchant, Nagad. Return Policy: Customers can check the product in front of the delivery rider. Size exchange is available within 3 days if tags are intact.",
                ProcessingStatus = KnowledgeProcessingStatus.Ready,
                ChunkCount = 2
            };
            db.KnowledgeSources.Add(faqSource);
            db.KnowledgeChunks.AddRange(
                new KnowledgeChunk
                {
                    TenantId = tenant.Id,
                    KnowledgeSourceId = faqSource.Id,
                    Content = "Delivery Charge: Inside Dhaka ৳70 (24-48 hours), Outside Dhaka ৳130 (2-4 days via Steadfast/Pathao). Payment Methods: Cash on Delivery (COD), bKash, and Nagad accepted."
                },
                new KnowledgeChunk
                {
                    TenantId = tenant.Id,
                    KnowledgeSourceId = faqSource.Id,
                    Content = "Return & Exchange Policy: Customers can inspect items in front of the delivery rider. Easy size exchange within 3 days with intact tags."
                }
            );

            // Categories & Products
            var menCat = new ProductCategory { TenantId = tenant.Id, Name = "Men's Fashion" };
            var winterCat = new ProductCategory { TenantId = tenant.Id, Name = "Winter Collection" };
            db.ProductCategories.AddRange(menCat, winterCat);

            var blackShirt = new Product
            {
                TenantId = tenant.Id,
                CategoryId = menCat.Id,
                Name = "Black Casual Shirt",
                Description = "100% breathable cotton slim-fit black casual shirt ideal for office and evening wear.",
                Sku = "SHIRT-BLK-001",
                Price = 1250m,
                IsActive = true
            };
            var hoodie = new Product
            {
                TenantId = tenant.Id,
                CategoryId = winterCat.Id,
                Name = "Premium Fleece Hoodie - Navy",
                Description = "340 GSM warm cotton fleece winter hoodie with kangaroo pocket.",
                Sku = "HOOD-NVY-002",
                Price = 1850m,
                DiscountPrice = 1590m,
                IsActive = true
            };
            var panjabi = new Product
            {
                TenantId = tenant.Id,
                CategoryId = menCat.Id,
                Name = "Olive Cotton Panjabi",
                Description = "Soft embroidered cotton Panjabi for festive occasions.",
                Sku = "PANJ-OLV-003",
                Price = 2200m,
                IsActive = true
            };
            db.Products.AddRange(blackShirt, hoodie, panjabi);

            var variants = new[]
            {
                (Product: blackShirt, Sku: "SHIRT-BLK-001-M", Size: "M", Color: "Black", Stock: 10),
                (Product: blackShirt, Sku: "SHIRT-BLK-001-L", Size: "L", Color: "Black", Stock: 9),
                (Product: blackShirt, Sku: "SHIRT-BLK-001-XL", Size: "XL", Color: "Black", Stock: 6),
                (Product: hoodie, Sku: "HOOD-NVY-002-L", Size: "L", Color: "Navy", Stock: 14),
                (Product: hoodie, Sku: "HOOD-NVY-002-XL", Size: "XL", Color: "Navy", Stock: 3),
                (Product: panjabi, Sku: "PANJ-OLV-003-40", Size: "40", Color: "Olive", Stock: 8)
            };

            ProductVariant? firstVariant = null;
            foreach (var v in variants)
            {
                var pv = new ProductVariant
                {
                    TenantId = tenant.Id,
                    ProductId = v.Product.Id,
                    Sku = v.Sku,
                    Size = v.Size,
                    Color = v.Color,
                    IsActive = true
                };
                firstVariant ??= pv;
                db.ProductVariants.Add(pv);
                db.Inventories.Add(new Inventory
                {
                    TenantId = tenant.Id,
                    ProductVariantId = pv.Id,
                    AvailableQuantity = v.Stock,
                    LowStockThreshold = 5
                });
                db.InventoryTransactions.Add(new InventoryTransaction
                {
                    TenantId = tenant.Id,
                    ProductVariantId = pv.Id,
                    TransactionType = InventoryTransactionType.InitialStock,
                    Quantity = v.Stock,
                    ReferenceType = "Seed",
                    Notes = "Initial demo stock",
                    CreatedBy = owner.Id
                });
            }

            // Sample Customer, Conversation, Messages, Lead, Order
            var customer = new Customer
            {
                TenantId = tenant.Id,
                DisplayName = "Tanvir Ahmed",
                PhoneNumber = "+8801712345678",
                District = "Dhaka",
                Area = "Dhanmondi",
                LabelsJson = "[\"VIP\",\"Repeat Buyer\"]"
            };
            db.Customers.Add(customer);

            db.CustomerIdentities.Add(new CustomerIdentity
            {
                TenantId = tenant.Id,
                CustomerId = customer.Id,
                ConnectedChannelId = channel.Id,
                ChannelType = ChannelType.FacebookMessenger,
                ExternalUserId = "psid_tanvir_001"
            });

            var conv = new Conversation
            {
                TenantId = tenant.Id,
                ConnectedChannelId = channel.Id,
                CustomerId = customer.Id,
                ExternalConversationId = "conv_tanvir_001",
                Status = ConversationStatus.Open,
                HandlingMode = ConversationHandlingMode.AiEnabled,
                UnreadCount = 1,
                LastMessagePreview = "জি, আমাদের Black Casual Shirt available আছে। দাম ৳১,২৫০। আপনার কোন size প্রয়োজন?",
                LastMessageAt = DateTimeOffset.UtcNow.AddMinutes(-12)
            };
            db.Conversations.Add(conv);

            db.Messages.AddRange(
                new Message
                {
                    TenantId = tenant.Id,
                    ConversationId = conv.Id,
                    Direction = MessageDirection.Inbound,
                    MessageType = MessageType.Text,
                    Content = "Apnader black color-er shirt ache?",
                    SenderType = MessageSenderType.Customer,
                    DeliveryStatus = MessageDeliveryStatus.Delivered,
                    CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-13)
                },
                new Message
                {
                    TenantId = tenant.Id,
                    ConversationId = conv.Id,
                    Direction = MessageDirection.Outbound,
                    MessageType = MessageType.Text,
                    Content = "জি, আমাদের Black Casual Shirt available আছে। দাম ৳১,২৫০। Size M, L এবং XL স্টকে আছে। আপনার কোন size প্রয়োজন?",
                    SenderType = MessageSenderType.Ai,
                    DeliveryStatus = MessageDeliveryStatus.Sent,
                    CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-12)
                }
            );

            db.Leads.Add(new Lead
            {
                TenantId = tenant.Id,
                CustomerId = customer.Id,
                ConversationId = conv.Id,
                LeadSource = "FacebookMessenger",
                Status = LeadStatus.Interested,
                InterestedProductId = blackShirt.Id,
                AssignedToUserId = owner.Id,
                Notes = "Asked about Black Casual Shirt via Messenger"
            });

            var order = new Order
            {
                TenantId = tenant.Id,
                CustomerId = customer.Id,
                ConversationId = conv.Id,
                OrderNumber = "BP-2026-0001",
                Status = OrderStatus.Confirmed,
                SubTotal = 1250m,
                DiscountAmount = 0m,
                DeliveryCharge = 70m,
                TotalAmount = 1320m,
                PaymentMethod = PaymentMethod.Cod,
                PaymentStatus = PaymentStatus.Unpaid,
                ShippingAddressJson = "{\"fullName\":\"Tanvir Ahmed\",\"phoneNumber\":\"+8801712345678\",\"district\":\"Dhaka\",\"area\":\"Dhanmondi\",\"addressLine\":\"Road 7/A, House 14\"}"
            };
            db.Orders.Add(order);
            db.OrderItems.Add(new OrderItem
            {
                TenantId = tenant.Id,
                OrderId = order.Id,
                ProductId = blackShirt.Id,
                ProductVariantId = firstVariant?.Id,
                ProductNameSnapshot = "Black Casual Shirt (M / Black)",
                Sku = "SHIRT-BLK-001-M",
                Quantity = 1,
                UnitPrice = 1250m,
                TotalPrice = 1250m
            });

            db.ContentPosts.Add(new ContentPost
            {
                TenantId = tenant.Id,
                ProductId = hoodie.Id,
                Title = "Winter Fleece Hoodie Launch",
                Headline = "শীতের স্টাইলে নতুন চমক! Premium Fleece Hoodie এখন ডিসকাউন্টে!",
                Caption = "শীতের সন্ধ্যায় আরাম আর স্টাইল একসাথে! আমাদের 340 GSM Premium Fleece Hoodie এখন মাত্র ৳১,৫৯০ (রেগুলার প্রাইস ৳১,৮৫০)। সারা বাংলাদেশে হোম ডেলিভারি ও ক্যাশ অন ডেলিভারি সুবিধা। অর্ডার করতে ইনবক্স করুন এখনই!",
                CallToAction = "অর্ডার করতে ইনবক্স করুন বা কমেন্টে আপনার সাইজ লিখুন!",
                HashtagsJson = "[\"#DhakaStyleHouse\",\"#WinterCollectionBD\",\"#FCommerceBD\",\"#MensFashionBD\"]",
                ImagePrompt = "Studio editorial fashion photography of a Bangladeshi model wearing a navy blue fleece hoodie in Dhaka winter golden hour, clean minimal backdrop",
                Platform = ContentPlatform.Facebook,
                Status = ContentStatus.Draft,
                CreatedBy = owner.Id
            });

            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Backfill display metadata on existing plans if migrating from initial schema
            var existingPlans = await db.SubscriptionPlans.ToListAsync(cancellationToken);
            var changed = false;
            foreach (var p in existingPlans.Where(x => x.FeaturesJson == "[]" || string.IsNullOrWhiteSpace(x.Tagline)))
            {
                changed = true;
                switch (p.Name)
                {
                    case "Starter":
                        p.Tagline = "For new F-commerce sellers";
                        p.DisplayOrder = 1;
                        p.AllowContentScheduling = false;
                        p.FeaturesJson = "[\"1 Facebook Page\",\"1 team member\",\"Up to 100 products\",\"500 AI credits / month\",\"AI inbox & human handover\"]";
                        break;
                    case "Growth":
                        p.Tagline = "For growing businesses";
                        p.DisplayOrder = 2;
                        p.IsPopular = true;
                        p.FeaturesJson = "[\"2 Facebook Pages\",\"3 team members\",\"Up to 1,000 products\",\"2,500 AI credits / month\",\"Full marketing studio & scheduling\"]";
                        break;
                    case "Business":
                        p.Tagline = "For established stores";
                        p.DisplayOrder = 3;
                        p.FeaturesJson = "[\"5 Facebook Pages\",\"10 team members\",\"Up to 5,000 products\",\"10,000 AI credits / month\",\"Advanced analytics & priority support\"]";
                        break;
                    case "Agency":
                        p.Tagline = "For agencies and teams";
                        p.DisplayOrder = 4;
                        p.FeaturesJson = "[\"20 Facebook Pages\",\"30 team members\",\"Up to 25,000 products\",\"50,000 AI credits / month\",\"Dedicated onboarding support\"]";
                        break;
                }
            }
            if (changed) await db.SaveChangesAsync(cancellationToken);
        }

        // 6. Ensure demo user is NOT Platform Super Admin, and promote rezwan.aiub10@gmail.com
        var demoOwnerUser = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == "OWNER@BIZPILOT.AI", cancellationToken);
        if (demoOwnerUser is not null && demoOwnerUser.IsPlatformSuperAdmin)
        {
            demoOwnerUser.IsPlatformSuperAdmin = false;
            await db.SaveChangesAsync(cancellationToken);
        }

        const string superAdminEmail = "rezwan.aiub10@gmail.com";
        var superAdminNorm = superAdminEmail.ToUpperInvariant();
        var superAdminUser = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == superAdminNorm, cancellationToken);
        if (superAdminUser is not null)
        {
            if (!superAdminUser.IsPlatformSuperAdmin)
            {
                superAdminUser.IsPlatformSuperAdmin = true;
                await db.SaveChangesAsync(cancellationToken);
            }
        }
        else
        {
            var growthPlan = await db.SubscriptionPlans.FirstAsync(p => p.Name == "Growth", cancellationToken);
            var ownerRole = existingRoles[SystemRoles.BusinessOwner];

            superAdminUser = new User
            {
                FullName = "Rezwanul Haque",
                Email = superAdminEmail,
                NormalizedEmail = superAdminNorm,
                PasswordHash = passwordHasher.Hash("Rezwan@Qai2026!"),
                IsEmailVerified = true,
                IsPlatformSuperAdmin = true
            };
            db.Users.Add(superAdminUser);

            var adminTenant = new Tenant
            {
                Name = "QareebAI Admin Workspace",
                Slug = "qareebai-admin",
                BusinessType = "Software & AI Automation",
                DefaultLanguage = "bn",
                Currency = "BDT",
                TimeZone = "Asia/Dhaka"
            };
            db.Tenants.Add(adminTenant);
            await db.SaveChangesAsync(cancellationToken);

            db.TenantMembers.Add(new TenantMember
            {
                TenantId = adminTenant.Id,
                UserId = superAdminUser.Id,
                RoleId = ownerRole.Id,
                Status = TenantMemberStatus.Active
            });
            db.TenantSubscriptions.Add(new TenantSubscription
            {
                TenantId = adminTenant.Id,
                SubscriptionPlanId = growthPlan.Id,
                Status = SubscriptionStatus.Active,
                StartDate = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        // 7. Seed dedicated Meta App Review tester account (hidden from UI)
        const string metaReviewEmail = "metareview@qareebai.com";
        var metaReviewNorm = metaReviewEmail.ToUpperInvariant();
        if (!await db.Users.AnyAsync(u => u.NormalizedEmail == metaReviewNorm, cancellationToken))
        {
            var growthPlan = await db.SubscriptionPlans.FirstAsync(p => p.Name == "Growth", cancellationToken);
            var ownerRole = existingRoles[SystemRoles.BusinessOwner];

            var reviewer = new User
            {
                FullName = "Meta App Reviewer",
                Email = metaReviewEmail,
                NormalizedEmail = metaReviewNorm,
                PasswordHash = passwordHasher.Hash("MetaReview@2026#Qai"),
                IsEmailVerified = true,
                IsPlatformSuperAdmin = false
            };
            db.Users.Add(reviewer);

            var reviewTenant = new Tenant
            {
                Name = "QareebAI Review Store",
                Slug = "qareebai-review-store",
                BusinessType = "Clothing & Fashion",
                DefaultLanguage = "en",
                Currency = "BDT",
                TimeZone = "Asia/Dhaka"
            };
            db.Tenants.Add(reviewTenant);
            await db.SaveChangesAsync(cancellationToken);

            tenantContext.SetSystemTenantScope(reviewTenant.Id);

            db.TenantMembers.Add(new TenantMember
            {
                TenantId = reviewTenant.Id,
                UserId = reviewer.Id,
                RoleId = ownerRole.Id,
                Status = TenantMemberStatus.Active
            });
            db.TenantSubscriptions.Add(new TenantSubscription
            {
                TenantId = reviewTenant.Id,
                SubscriptionPlanId = growthPlan.Id,
                Status = SubscriptionStatus.Active,
                StartDate = DateTimeOffset.UtcNow
            });

            var reviewAgent = new AiAgent
            {
                TenantId = reviewTenant.Id,
                Name = "QareebAI Sales Assistant",
                SystemPrompt = "You are a helpful sales assistant. Answer customer questions accurately using the product catalog.",
                Language = "Both",
                Tone = "Friendly",
                IsEnabled = true,
                HumanHandoffEnabled = true,
                ConfidenceThreshold = 0.70m
            };
            db.AiAgents.Add(reviewAgent);
            await db.SaveChangesAsync(cancellationToken);

            foreach (var tool in new[] { "search_products", "get_product_details", "check_inventory", "create_lead", "create_order", "assign_human_agent" })
            {
                db.AiAgentTools.Add(new AiAgentTool
                {
                    TenantId = reviewTenant.Id,
                    AiAgentId = reviewAgent.Id,
                    ToolCode = tool,
                    IsEnabled = true
                });
            }

            var reviewProd = new Product
            {
                TenantId = reviewTenant.Id,
                Name = "Classic Cotton Polo Shirt",
                Description = "Breathable cotton polo shirt for everyday wear.",
                Sku = "REV-POLO-001",
                Price = 950m,
                IsActive = true
            };
            db.Products.Add(reviewProd);
            await db.SaveChangesAsync(cancellationToken);

            var reviewVariant = new ProductVariant
            {
                TenantId = reviewTenant.Id,
                ProductId = reviewProd.Id,
                Sku = "REV-POLO-001-L-BLK",
                Size = "L",
                Color = "Black",
                IsActive = true
            };
            db.ProductVariants.Add(reviewVariant);
            await db.SaveChangesAsync(cancellationToken);

            db.Inventories.Add(new Inventory
            {
                TenantId = reviewTenant.Id,
                ProductVariantId = reviewVariant.Id,
                AvailableQuantity = 20,
                ReservedQuantity = 0,
                LowStockThreshold = 5
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        tenantContext.Clear();
    }
}
