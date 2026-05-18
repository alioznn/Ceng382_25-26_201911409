using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Services;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Data;

public static class DbSeeder
{
    private const string DevPassword = "Password123!";

    private const string CatererAnkaraName = "Ankara Lezzet Catering";
    private const string CatererIstanbulName = "İstanbul Fusion Events";

    /// <summary>
    /// Stable Unsplash CDN URLs (Imgix-backed). Direct images.unsplash.com with crop, format, and mild tone
    /// adjustment to avoid blown-out / overexposed cards in the MVC UI.
    /// </summary>
    private static string Unsplash(string photoIdWithPrefix) =>
        $"https://images.unsplash.com/{photoIdWithPrefix}?auto=format&fit=crop&w=800&q=78&fm=jpg&exp=-12&sat=-5";

    /// <summary>Canonical image per CampusCater seed title (unique per caterer in our demo).</summary>
    private static readonly Dictionary<string, string> CampusCaterImageUrlsByTitle = new(StringComparer.Ordinal)
    {
        // Ankara
        ["Executive Lunch Box"] = Unsplash("photo-1546069901-ba9599a7e63c"),
        ["Anatolian Meze Platter"] = "/images/Anatolian Meze Platter.jfif",
        ["Ankara Sunrise Breakfast Box"] = "/images/Ankara Sunrise Breakfast Box.jfif",
        ["Garden Vegan Power Bowl"] = "/images/Garden Vegan Power Bowl.jfif",
        ["Trattoria Pasta Tray (serves 8)"] = Unsplash("photo-1621996346565-e3dbc646d9a9"),
        ["Patisserie Dessert Platter"] = "/images/Patisserie Dessert Platter.jfif",
        // İstanbul
        ["Fusion Wedding Buffet (per guest)"] = "/images/Fusion Wedding Buffet (per guest).jfif",
        ["Bosphorus Coffee Break Package"] = Unsplash("photo-1509042239860-f550ce710b93"),
        ["Levent Corporate Sandwich Set"] = Unsplash("photo-1528735602780-2552fd46c7af"),
        ["Ottoman Palace Traditional Menu (per guest)"] = Unsplash("photo-1604908176997-125f25cc6f3d"),
        ["Aegean Mezze & Seafood Board"] = "/images/Aegean Mezze & Seafood Board.jfif"
    };

    private static string ImageUrlForCampusCaterTitle(string title) =>
        CampusCaterImageUrlsByTitle.TryGetValue(title, out var url)
            ? url
            : Unsplash("photo-1546069901-ba9599a7e63c");

    public static async Task SeedAsync(AppDbContext db, IPasswordHasherService passwordHasher)
    {
        var isFreshDatabase = !await db.AppUsers.AnyAsync();

        if (isFreshDatabase)
        {
            var now = DateTime.UtcNow;

            var admin = new AppUser
            {
                Id = 1,
                Email = "admin@catering.local",
                DisplayName = "System Admin",
                PasswordHash = string.Empty,
                Role = UserRole.Admin,
                CreatedAtUtc = now
            };

            var catererUser1 = new AppUser
            {
                Id = 2,
                Email = "chef.ankara@catering.local",
                DisplayName = "Ayşe Yılmaz",
                PasswordHash = string.Empty,
                Role = UserRole.Caterer,
                CreatedAtUtc = now
            };

            var catererUser2 = new AppUser
            {
                Id = 3,
                Email = "events.istanbul@catering.local",
                DisplayName = "Mehmet Kaya",
                PasswordHash = string.Empty,
                Role = UserRole.Caterer,
                CreatedAtUtc = now
            };

            var endUser1 = new AppUser
            {
                Id = 4,
                Email = "elif.demir@example.com",
                DisplayName = "Elif Demir",
                PasswordHash = string.Empty,
                Role = UserRole.User,
                CreatedAtUtc = now
            };

            var endUser2 = new AppUser
            {
                Id = 5,
                Email = "can.ozturk@example.com",
                DisplayName = "Can Öztürk",
                PasswordHash = string.Empty,
                Role = UserRole.User,
                CreatedAtUtc = now
            };

            foreach (var user in new[] { admin, catererUser1, catererUser2, endUser1, endUser2 })
                user.PasswordHash = passwordHasher.HashPassword(user, DevPassword);

            db.AppUsers.AddRange(admin, catererUser1, catererUser2, endUser1, endUser2);

            var profile1 = new CatererProfile
            {
                Id = 1,
                AppUserId = catererUser1.Id,
                BusinessName = CatererAnkaraName,
                Description = "Corporate lunches and celebration trays across Ankara.",
                AddressLine = "Kızılay Mahallesi, Atatürk Bulvarı No:12",
                City = "Ankara",
                Latitude = 39.9334,
                Longitude = 32.8597,
                Phone = "+90 312 555 0101"
            };

            var profile2 = new CatererProfile
            {
                Id = 2,
                AppUserId = catererUser2.Id,
                BusinessName = CatererIstanbulName,
                Description = "Fusion menus for weddings and tech events.",
                AddressLine = "Levent Plaza, Büyükdere Cd. No:100",
                City = "İstanbul",
                Latitude = 41.0782,
                Longitude = 29.0171,
                Phone = "+90 212 555 0202"
            };

            db.CatererProfiles.AddRange(profile1, profile2);
            await db.SaveChangesAsync();
        }

        await EnsureCampusCaterExpandedMenuAsync(db);
        await SyncCampusCaterMenuImageUrlsAsync(db);

        if (!isFreshDatabase)
            return;

        var nowUtc = DateTime.UtcNow;
        var profile1Id = await db.CatererProfiles.Where(p => p.BusinessName == CatererAnkaraName).Select(p => p.Id)
            .FirstAsync();
        var profile2Id = await db.CatererProfiles.Where(p => p.BusinessName == CatererIstanbulName).Select(p => p.Id)
            .FirstAsync();

        var lunchBox = await db.MenuItems.AsNoTracking()
            .FirstAsync(m => m.CatererProfileId == profile1Id && m.Title == "Executive Lunch Box");
        var weddingBuffet = await db.MenuItems.AsNoTracking()
            .FirstAsync(m => m.CatererProfileId == profile2Id && m.Title == "Fusion Wedding Buffet (per guest)");

        var chickenOptId = await db.MenuItemOptions.AsNoTracking()
            .Where(o => o.Name == "Grilled chicken" && db.MenuItemOptionGroups.Any(g =>
                g.Id == o.MenuItemOptionGroupId && g.MenuItemId == lunchBox.Id))
            .Select(o => o.Id).FirstAsync();
        var dessertOptId = await db.MenuItemOptions.AsNoTracking()
            .Where(o => o.Name == "Extra dessert bite" && db.MenuItemOptionGroups.Any(g =>
                g.Id == o.MenuItemOptionGroupId && g.MenuItemId == lunchBox.Id))
            .Select(o => o.Id).FirstAsync();
        var platedServiceOptId = await db.MenuItemOptions.AsNoTracking()
            .Where(o => o.Name == "Plated service" && db.MenuItemOptionGroups.Any(g =>
                g.Id == o.MenuItemOptionGroupId && g.MenuItemId == weddingBuffet.Id))
            .Select(o => o.Id).FirstAsync();

        db.Carts.AddRange(
            new Cart
            {
                Id = 1,
                AppUserId = 4,
                UpdatedAtUtc = nowUtc
            },
            new Cart
            {
                Id = 2,
                AppUserId = 5,
                UpdatedAtUtc = nowUtc
            });

        db.CartItems.Add(new CartItem
        {
            Id = 1,
            CartId = 1,
            MenuItemId = lunchBox.Id,
            Quantity = 2,
            UnitPriceSnapshot = lunchBox.Price
        });

        db.CartItemOptions.AddRange(
            new CartItemOption { Id = 1, CartItemId = 1, MenuItemOptionId = chickenOptId },
            new CartItemOption { Id = 2, CartItemId = 1, MenuItemOptionId = dessertOptId });

        db.Orders.Add(new Order
        {
            Id = 1,
            AppUserId = 4,
            CatererProfileId = profile2Id,
            Status = OrderStatus.Completed,
            PaymentStatus = PaymentStatus.SimulatedSuccess,
            Subtotal = 1900.00m,
            TaxAmount = 0m,
            Total = 1900.00m,
            CreatedAtUtc = nowUtc.AddDays(-3),
            CompletedAtUtc = nowUtc.AddDays(-2)
        });

        db.OrderItems.Add(new OrderItem
        {
            Id = 1,
            OrderId = 1,
            MenuItemId = weddingBuffet.Id,
            Quantity = 2,
            UnitPrice = weddingBuffet.Price,
            LineTotal = weddingBuffet.Price * 2
        });

        db.OrderItemOptions.Add(new OrderItemOption
        {
            Id = 1,
            OrderItemId = 1,
            MenuItemOptionId = platedServiceOptId
        });

        db.Ratings.AddRange(
            new Rating
            {
                Id = 1,
                AppUserId = 4,
                OrderId = 1,
                TargetType = RatingTargetType.Caterer,
                CatererProfileId = profile2Id,
                Stars = 5,
                Comment = "Setup was flawless.",
                CreatedAtUtc = nowUtc.AddDays(-2)
            },
            new Rating
            {
                Id = 2,
                AppUserId = 4,
                OrderId = 1,
                TargetType = RatingTargetType.MenuItem,
                MenuItemId = weddingBuffet.Id,
                Stars = 4,
                Comment = "Guests loved the vegan lane.",
                CreatedAtUtc = nowUtc.AddDays(-2)
            });

        db.SystemLogs.Add(new SystemLog
        {
            Id = 1,
            EventType = LogEventType.System,
            Message = "Database seeded for development.",
            Details = null,
            AppUserId = 1,
            CreatedAtUtc = nowUtc
        });

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Upserts CampusCater demo menu items (11 total) for Ankara and İstanbul caterers.
    /// Safe on existing databases: skips items that already exist for the same caterer and title.
    /// </summary>
    public static async Task EnsureCampusCaterExpandedMenuAsync(AppDbContext db)
    {
        var ankaraId = await db.CatererProfiles.AsNoTracking()
            .Where(p => p.BusinessName == CatererAnkaraName)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();

        var istanbulId = await db.CatererProfiles.AsNoTracking()
            .Where(p => p.BusinessName == CatererIstanbulName)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();

        if (ankaraId is null || istanbulId is null)
            return;

        foreach (var spec in GetCampusCaterMenuSpecs(ankaraId.Value, istanbulId.Value))
        {
            var exists = await db.MenuItems.AnyAsync(
                m => m.CatererProfileId == spec.CatererProfileId && m.Title == spec.Title);
            if (exists)
                continue;

            var item = new MenuItem
            {
                CatererProfileId = spec.CatererProfileId,
                Title = spec.Title,
                Description = spec.Description,
                Price = spec.Price,
                ImageUrl = ImageUrlForCampusCaterTitle(spec.Title),
                IsAvailable = true
            };

            foreach (var g in spec.Groups)
            {
                var group = new MenuItemOptionGroup
                {
                    Name = g.Name,
                    DisplayOrder = g.DisplayOrder,
                    MinSelections = g.MinSelections,
                    MaxSelections = g.MaxSelections
                };

                foreach (var o in g.Options)
                {
                    group.Options.Add(new MenuItemOption
                    {
                        Name = o.Name,
                        PriceChange = o.PriceChange,
                        DisplayOrder = o.DisplayOrder,
                        IsRemovableIngredient = o.IsRemovableIngredient
                    });
                }

                item.OptionGroups.Add(group);
            }

            db.MenuItems.Add(item);
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Updates ImageUrl for existing CampusCater seed menu rows so broken or stale URLs are fixed without duplicating items.
    /// </summary>
    private static async Task SyncCampusCaterMenuImageUrlsAsync(AppDbContext db)
    {
        var catererIds = await db.CatererProfiles.AsNoTracking()
            .Where(p => p.BusinessName == CatererAnkaraName || p.BusinessName == CatererIstanbulName)
            .Select(p => p.Id)
            .ToListAsync();

        if (catererIds.Count == 0)
            return;

        var titles = CampusCaterImageUrlsByTitle.Keys.ToList();

        var items = await db.MenuItems
            .Where(m => catererIds.Contains(m.CatererProfileId) && titles.Contains(m.Title))
            .ToListAsync();

        var changed = false;
        foreach (var m in items)
        {
            if (!CampusCaterImageUrlsByTitle.TryGetValue(m.Title, out var desired))
                continue;
            if (m.ImageUrl != desired)
            {
                m.ImageUrl = desired;
                changed = true;
            }
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    private static IReadOnlyList<MenuSeedSpec> GetCampusCaterMenuSpecs(int ankaraId, int istanbulId) =>
    [
        new MenuSeedSpec(ankaraId, "Executive Lunch Box", "Lunch box · Seasonal greens, warm grain, and your choice of protein with a dessert bite.",
            285.00m,
            [
                new GroupSeed("Protein choice", 1, 1, 1,
                [
                    new OptionSeed("Grilled chicken", 0, 1, false),
                    new OptionSeed("Beef tenderloin", 65, 2, false),
                    new OptionSeed("Baked falafel (vegan)", 0, 3, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 3, 2,
                [
                    new OptionSeed("Walnuts (salad)", -10, 1, true),
                    new OptionSeed("Red onion", 0, 2, true),
                    new OptionSeed("Feta cheese", 0, 3, true)
                ]),
                new GroupSeed("Sauces", 0, 2, 3,
                [
                    new OptionSeed("Tahini lemon", 0, 1, false),
                    new OptionSeed("Sumac yogurt", 15, 2, false),
                    new OptionSeed("Chili oil (hot)", 0, 3, false)
                ]),
                new GroupSeed("Drink options", 0, 2, 4,
                [
                    new OptionSeed("Sparkling water", 25, 1, false),
                    new OptionSeed("Fresh orange juice", 35, 2, false),
                    new OptionSeed("Turkish tea", 0, 3, false)
                ]),
                new GroupSeed("Extras", 0, 2, 5,
                [
                    new OptionSeed("Extra dessert bite", 35, 1, false),
                    new OptionSeed("Seasonal soup cup", 40, 2, false)
                ])
            ]),

        new MenuSeedSpec(ankaraId, "Anatolian Meze Platter", "Mezze platter · Seven cold mezes, warm lavash, olives, and herb oil.",
            420.50m,
            [
                new GroupSeed("Dip trio focus", 1, 2, 1,
                [
                    new OptionSeed("Classic hummus trio", 0, 1, false),
                    new OptionSeed("Smoky eggplant + walnut", 20, 2, false),
                    new OptionSeed("Spicy muhammara", 15, 3, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 2, 2,
                [
                    new OptionSeed("Dill (allergen)", 0, 1, true),
                    new OptionSeed("Pomegranate seeds", 0, 2, true)
                ]),
                new GroupSeed("Sauces & oils", 0, 2, 3,
                [
                    new OptionSeed("Extra virgin drizzle", 0, 1, false),
                    new OptionSeed("Aleppo pepper oil", 10, 2, false)
                ]),
                new GroupSeed("Drink pairing", 0, 1, 4,
                [
                    new OptionSeed("Ayran", 0, 1, false),
                    new OptionSeed("House lemonade", 25, 2, false)
                ])
            ]),

        new MenuSeedSpec(ankaraId, "Ankara Sunrise Breakfast Box", "Breakfast box · Simit, cheeses, honeycomb, olives, cucumber-tomato, and jam.",
            195.00m,
            [
                new GroupSeed("Protein choice", 1, 1, 1,
                [
                    new OptionSeed("Village eggs (soft boiled)", 0, 1, false),
                    new OptionSeed("Grilled sucuk", 35, 2, false),
                    new OptionSeed("Smoked salmon", 55, 3, false)
                ]),
                new GroupSeed("Bread style", 1, 1, 2,
                [
                    new OptionSeed("Classic simit", 0, 1, false),
                    new OptionSeed("Wholegrain roll", 0, 2, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 3, 3,
                [
                    new OptionSeed("Honeycomb", 0, 1, true),
                    new OptionSeed("Olives", 0, 2, true),
                    new OptionSeed("Walnuts", 0, 3, true)
                ]),
                new GroupSeed("Drink options", 0, 2, 4,
                [
                    new OptionSeed("Filter coffee", 0, 1, false),
                    new OptionSeed("Fresh orange juice", 30, 2, false)
                ])
            ]),

        new MenuSeedSpec(ankaraId, "Garden Vegan Power Bowl", "Vegan bowl · Roasted chickpeas, quinoa, seasonal veg, and citrus tahini.",
            225.00m,
            [
                new GroupSeed("Base", 1, 1, 1,
                [
                    new OptionSeed("Mixed greens", 0, 1, false),
                    new OptionSeed("Warm quinoa base", 0, 2, false)
                ]),
                new GroupSeed("Plant protein", 1, 1, 2,
                [
                    new OptionSeed("Crispy falafel", 0, 1, false),
                    new OptionSeed("Marinated tofu", 0, 2, false),
                    new OptionSeed("Smoked tempeh", 25, 3, false)
                ]),
                new GroupSeed("Sauces", 0, 2, 3,
                [
                    new OptionSeed("Citrus tahini", 0, 1, false),
                    new OptionSeed("Green herb dressing", 0, 2, false),
                    new OptionSeed("Harissa drizzle", 10, 3, false)
                ]),
                new GroupSeed("Extras", 0, 3, 4,
                [
                    new OptionSeed("Avocado half", 45, 1, false),
                    new OptionSeed("Pickled red cabbage", 15, 2, false),
                    new OptionSeed("Toasted seeds mix", 10, 3, false)
                ])
            ]),

        new MenuSeedSpec(ankaraId, "Trattoria Pasta Tray (serves 8)", "Pasta tray · Oven-ready tray with salad and garlic bread.",
            1180.00m,
            [
                new GroupSeed("Pasta type", 1, 1, 1,
                [
                    new OptionSeed("Penne arrabbiata", 0, 1, false),
                    new OptionSeed("Fettuccine Alfredo", 40, 2, false),
                    new OptionSeed("Baked lasagna sheets", 60, 3, false)
                ]),
                new GroupSeed("Sauce intensity", 1, 1, 2,
                [
                    new OptionSeed("Mild", 0, 1, false),
                    new OptionSeed("Classic", 0, 2, false),
                    new OptionSeed("Extra spicy", 0, 3, false)
                ]),
                new GroupSeed("Protein add-on", 0, 1, 3,
                [
                    new OptionSeed("Grilled chicken strips", 120, 1, false),
                    new OptionSeed("Beef ragù upgrade", 150, 2, false)
                ]),
                new GroupSeed("Service style", 1, 1, 4,
                [
                    new OptionSeed("Disposable trays + tongs", 0, 1, false),
                    new OptionSeed("Porcelain buffet setup", 180, 2, false)
                ]),
                new GroupSeed("Extras", 0, 2, 5,
                [
                    new OptionSeed("Extra garlic bread", 45, 1, false),
                    new OptionSeed("Caesar side salad", 55, 2, false)
                ])
            ]),

        new MenuSeedSpec(ankaraId, "Patisserie Dessert Platter", "Dessert platter · Mini baklava, brownie bites, fruit, and chocolate dip.",
            365.00m,
            [
                new GroupSeed("Chocolate drizzle", 0, 1, 1,
                [
                    new OptionSeed("Dark chocolate sauce", 25, 1, false),
                    new OptionSeed("White chocolate sauce", 25, 2, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 2, 2,
                [
                    new OptionSeed("Pistachio garnish", 0, 1, true),
                    new OptionSeed("Hazelnut praline crunch", 0, 2, true)
                ]),
                new GroupSeed("Service style", 1, 1, 3,
                [
                    new OptionSeed("Disposable platter", 0, 1, false),
                    new OptionSeed("Slate board + labels", 45, 2, false)
                ]),
                new GroupSeed("Drink pairing", 0, 1, 4,
                [
                    new OptionSeed("Turkish coffee (cezve)", 40, 1, false),
                    new OptionSeed("Mint tea", 0, 2, false)
                ])
            ]),

        new MenuSeedSpec(istanbulId, "Fusion Wedding Buffet (per guest)", "Wedding buffet · Live carving lane, mezze wall, vegan corner, and dessert bar.",
            950.00m,
            [
                new GroupSeed("Service style", 1, 1, 1,
                [
                    new OptionSeed("Plated service", 120, 1, false),
                    new OptionSeed("Family-style tables", 0, 2, false),
                    new OptionSeed("Hybrid stations", 80, 3, false)
                ]),
                new GroupSeed("Drink package", 1, 1, 2,
                [
                    new OptionSeed("Soft drinks + infused water", 0, 1, false),
                    new OptionSeed("Mocktail bar", 85, 2, false),
                    new OptionSeed("Turkish tea & coffee service", 45, 3, false)
                ]),
                new GroupSeed("Protein lane upgrade", 0, 1, 3,
                [
                    new OptionSeed("Default carving (beef + chicken)", 0, 1, false),
                    new OptionSeed("Add sea bass fillet station", 140, 2, false)
                ]),
                new GroupSeed("Sauces & finishing", 0, 2, 4,
                [
                    new OptionSeed("Pomegranate reduction", 0, 1, false),
                    new OptionSeed("Truffle aioli (small)", 35, 2, false)
                ]),
                new GroupSeed("Extras", 0, 2, 5,
                [
                    new OptionSeed("Late-night börek station", 220, 1, false),
                    new OptionSeed("Kids’ finger food corner", 95, 2, false)
                ])
            ]),

        new MenuSeedSpec(istanbulId, "Bosphorus Coffee Break Package", "Coffee break package · Pastries, fruit skewers, and barista coffee for 20 guests.",
            4200.00m,
            [
                new GroupSeed("Coffee program", 1, 2, 1,
                [
                    new OptionSeed("Filter + Americano station", 0, 1, false),
                    new OptionSeed("Add cappuccino / latte", 350, 2, false),
                    new OptionSeed("Cold brew taps", 420, 3, false)
                ]),
                new GroupSeed("Pastry level", 1, 1, 2,
                [
                    new OptionSeed("Classic (simit + börek)", 0, 1, false),
                    new OptionSeed("Premium viennoiserie", 280, 2, false)
                ]),
                new GroupSeed("Dairy-free options", 0, 2, 3,
                [
                    new OptionSeed("Oat milk bar", 0, 1, false),
                    new OptionSeed("Vegan brownie bites", 120, 2, false)
                ]),
                new GroupSeed("Sauces & spreads", 0, 2, 4,
                [
                    new OptionSeed("Chocolate hazelnut spread", 0, 1, false),
                    new OptionSeed("Seasonal jam trio", 45, 2, false)
                ]),
                new GroupSeed("Service style", 1, 1, 5,
                [
                    new OptionSeed("Self-service buffet", 0, 1, false),
                    new OptionSeed("Hosted passing service", 600, 2, false)
                ])
            ]),

        new MenuSeedSpec(istanbulId, "Levent Corporate Sandwich Set", "Corporate sandwich set · Assorted sandwiches, wraps, and crudités for 15.",
            2890.00m,
            [
                new GroupSeed("Bread selection", 1, 1, 1,
                [
                    new OptionSeed("Multigrain loaf slices", 0, 1, false),
                    new OptionSeed("Buttery brioche buns", 35, 2, false)
                ]),
                new GroupSeed("Protein choice (featured tray)", 1, 1, 2,
                [
                    new OptionSeed("Roast turkey + cranberry", 0, 1, false),
                    new OptionSeed("Grilled halloumi + veg", 0, 2, false),
                    new OptionSeed("Smoked salmon + cream cheese", 120, 3, false)
                ]),
                new GroupSeed("Sauces", 0, 3, 3,
                [
                    new OptionSeed("Basil aioli", 0, 1, false),
                    new OptionSeed("Chipotle mayo", 0, 2, false),
                    new OptionSeed("Wholegrain mustard", 0, 3, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 3, 4,
                [
                    new OptionSeed("Pickles", 0, 1, true),
                    new OptionSeed("Tomato slices", 0, 2, true),
                    new OptionSeed("Arugula", 0, 3, true)
                ]),
                new GroupSeed("Extras", 0, 2, 5,
                [
                    new OptionSeed("Fruit bowl add-on", 180, 1, false),
                    new OptionSeed("Protein double-up", 220, 2, false)
                ]),
                new GroupSeed("Drink options", 0, 2, 6,
                [
                    new OptionSeed("Still & sparkling water", 0, 1, false),
                    new OptionSeed("Cold-pressed juice bottles", 260, 2, false)
                ])
            ]),

        new MenuSeedSpec(istanbulId, "Ottoman Palace Traditional Menu (per guest)", "Traditional Turkish menu · Soup, meze trio, charcoal kebab, and şekerpare.",
            780.00m,
            [
                new GroupSeed("Soup choice", 1, 1, 1,
                [
                    new OptionSeed("Mercimek çorbası", 0, 1, false),
                    new OptionSeed("Ezogelin", 0, 2, false),
                    new OptionSeed("Yayla çorbası", 0, 3, false)
                ]),
                new GroupSeed("Main course", 1, 1, 2,
                [
                    new OptionSeed("Adana + chicken şiş duo", 0, 1, false),
                    new OptionSeed("Imam bayildi (vegetarian)", 0, 2, false),
                    new OptionSeed("Sea bass (Izgara)", 95, 3, false)
                ]),
                new GroupSeed("Dessert", 1, 1, 3,
                [
                    new OptionSeed("Şekerpare", 0, 1, false),
                    new OptionSeed("Kazandibi", 25, 2, false)
                ]),
                new GroupSeed("Service style", 1, 1, 4,
                [
                    new OptionSeed("Banquet plating", 90, 1, false),
                    new OptionSeed("Shared meze + mains family style", 0, 2, false)
                ]),
                new GroupSeed("Sauces", 0, 2, 5,
                [
                    new OptionSeed("Cacık", 0, 1, false),
                    new OptionSeed("Acılı ezme", 0, 2, false)
                ]),
                new GroupSeed("Drink options", 0, 1, 6,
                [
                    new OptionSeed("Ayran service", 0, 1, false),
                    new OptionSeed("House şerbet", 35, 2, false)
                ])
            ]),

        new MenuSeedSpec(istanbulId, "Aegean Mezze & Seafood Board", "Mezze platter · Grilled octopus, citrus fennel salad, dips, and artisan bread.",
            520.00m,
            [
                new GroupSeed("Seafood mix", 1, 1, 1,
                [
                    new OptionSeed("Octopus + shrimp duo", 0, 1, false),
                    new OptionSeed("Calamari rings focus", 0, 2, false),
                    new OptionSeed("Salmon gravlax upgrade", 85, 3, false)
                ]),
                new GroupSeed("Citrus sauces", 0, 2, 2,
                [
                    new OptionSeed("Lemon herb vinaigrette", 0, 1, false),
                    new OptionSeed("Blood orange reduction", 20, 2, false)
                ]),
                new GroupSeed("Removable ingredients", 0, 2, 3,
                [
                    new OptionSeed("Capers", 0, 1, true),
                    new OptionSeed("Dill sprigs", 0, 2, true)
                ]),
                new GroupSeed("Drink options", 0, 2, 4,
                [
                    new OptionSeed("White wine pairing (non-alcoholic grape)", 0, 1, false),
                    new OptionSeed("Sparkling elderflower", 35, 2, false)
                ]),
                new GroupSeed("Extras", 0, 2, 5,
                [
                    new OptionSeed("Extra grilled bread", 30, 1, false),
                    new OptionSeed("Marinated olives upgrade", 25, 2, false)
                ])
            ])
    ];

    private sealed record OptionSeed(string Name, decimal PriceChange, int DisplayOrder, bool IsRemovableIngredient);

    private sealed record GroupSeed(
        string Name,
        int MinSelections,
        int MaxSelections,
        int DisplayOrder,
        IReadOnlyList<OptionSeed> Options);

    private sealed record MenuSeedSpec(
        int CatererProfileId,
        string Title,
        string Description,
        decimal Price,
        IReadOnlyList<GroupSeed> Groups);
}
