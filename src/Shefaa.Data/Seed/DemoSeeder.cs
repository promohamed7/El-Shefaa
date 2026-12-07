using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Core.Enums;

namespace Shefaa.Data.Seed;

/// <summary>
/// Demo data for presentations: people across Egypt, donations in every state, requests and chats, shortages, blood
/// requests, questions and sessions, ratings, reports and notifications. Runs once when Seed:Demo is true (it stops
/// when the demo accounts exist). Every person and phone-free detail is made up; every demo email ends in
/// @demo.wasla.inbyte.dev, which receives no mail. The four showcase accounts sign in with Seed:DemoPassword.
/// </summary>
public static class DemoSeeder
{
    public const string Domain = "demo.wasla.inbyte.dev";

    private static readonly Random Rng = new(2026);

    private sealed record Place(string Governorate, string District, double Lat, double Lng);

    // Real districts with approximate centres; each person and listing sits a little around one of them.
    private static readonly Place[] Places =
    [
        new("Cairo", "مدينة نصر", 30.0566, 31.3301), new("Cairo", "المعادي", 29.9602, 31.2569),
        new("Cairo", "مصر الجديدة", 30.0911, 31.3225), new("Cairo", "شبرا", 30.0849, 31.2446),
        new("Cairo", "حلوان", 29.8414, 31.3008), new("Cairo", "التجمع الخامس", 30.0074, 31.4913),
        new("Giza", "الدقي", 30.0384, 31.2108), new("Giza", "الهرم", 29.9909, 31.1580),
        new("Giza", "6 أكتوبر", 29.9285, 30.9188), new("Giza", "فيصل", 30.0130, 31.1700),
        new("Alexandria", "سموحة", 31.2156, 29.9426), new("Alexandria", "سيدي جابر", 31.2186, 29.9425),
        new("Alexandria", "المنتزه", 31.2840, 30.0156), new("Alexandria", "العجمي", 31.0973, 29.7604),
        new("Qalyubia", "بنها", 30.4660, 31.1848), new("Qalyubia", "شبرا الخيمة", 30.1286, 31.2422),
        new("Dakahlia", "المنصورة", 31.0409, 31.3785), new("Dakahlia", "طلخا", 31.0539, 31.3779),
        new("Sharqia", "الزقازيق", 30.5877, 31.5020), new("Gharbia", "طنطا", 30.7865, 31.0004),
        new("Gharbia", "المحلة الكبرى", 30.9697, 31.1669), new("Monufia", "شبين الكوم", 30.5594, 31.0106),
        new("Beheira", "دمنهور", 31.0341, 30.4682), new("Kafr El Sheikh", "كفر الشيخ", 31.1107, 30.9388),
        new("Damietta", "دمياط الجديدة", 31.4423, 31.6855), new("Port Said", "حي الشرق", 31.2653, 32.3019),
        new("Ismailia", "الإسماعيلية", 30.5965, 32.2715), new("Suez", "السويس", 29.9668, 32.5498),
        new("Faiyum", "الفيوم", 29.3084, 30.8428), new("Beni Suef", "بني سويف", 29.0661, 31.0994),
        new("Minya", "المنيا", 28.0871, 30.7618), new("Asyut", "أسيوط", 27.1809, 31.1837),
        new("Sohag", "سوهاج", 26.5591, 31.6957), new("Qena", "قنا", 26.1551, 32.7160),
        new("Luxor", "الأقصر", 25.6872, 32.6396), new("Aswan", "أسوان", 24.0889, 32.8998),
        new("Red Sea", "الغردقة", 27.2579, 33.8116),
    ];

    private static readonly string[] FirstMen =
        ["أحمد", "محمد", "محمود", "مصطفى", "عمر", "يوسف", "كريم", "خالد", "طارق", "هشام", "إسلام", "شريف", "وليد", "عمرو", "حسام", "مينا", "بيتر", "أيمن"];

    private static readonly string[] FirstWomen =
        ["منى", "سارة", "نورهان", "ياسمين", "مريم", "هبة", "دينا", "رنا", "إيمان", "نادية", "سلمى", "آية", "فاطمة", "مارينا", "شيماء", "ريهام"];

    private static readonly string[] LastNames =
        ["عبد الرحمن", "السيد", "حسن", "إبراهيم", "فؤاد", "منصور", "عادل", "سمير", "رشدي", "الشناوي", "عزت", "فتحي", "جرجس", "النجار", "الصاوي", "زكي"];

    private static readonly string[] Conditions =
    [
        "علبة مقفولة متفتحتش", "علبة مقفولة، الكرتونة سليمة", "مفتوحة وناقصة شريط واحد", "شريطين كاملين من غير علبة",
        "مفتوحة، فاضل أكتر من نصها", "اتصرفت زيادة عن الكورس، مقفولة",
    ];

    private static readonly string[] EquipmentConditions =
        ["مستعمل بحالة ممتازة", "استعمال شهرين بس", "شغال كويس ومعاه الشاحن", "محتاج تنضيف بسيط بس شغال"];

    private static readonly (string Hospital, string Governorate, double Lat, double Lng)[] Hospitals =
    [
        ("مستشفى القصر العيني", "Cairo", 30.0311, 31.2290), ("مستشفى الدمرداش", "Cairo", 30.0735, 31.2765),
        ("مستشفى الإسكندرية الجامعي", "Alexandria", 31.2001, 29.9060), ("مستشفى المنصورة الجامعي", "Dakahlia", 31.0430, 31.3540),
        ("مستشفى طنطا الجامعي", "Gharbia", 30.7930, 31.0010), ("مستشفى أسيوط الجامعي", "Asyut", 27.1870, 31.1660),
        ("مستشفى الزقازيق الجامعي", "Sharqia", 30.5880, 31.4850),
    ];

    private static T Pick<T>(IReadOnlyList<T> items) => items[Rng.Next(items.Count)];

    private static double Jitter(double value, double spread = 0.02) => value + (Rng.NextDouble() - 0.5) * 2 * spread;

    private static DateTime DaysAgo(double days) => DateTime.UtcNow.AddDays(-days).AddMinutes(-Rng.Next(0, 600));

    private static string Code() => Rng.Next(0, 10000).ToString("D4");

    /// <summary>Adds the demo data, once.</summary>
    public static async Task SeedAsync(
        ShefaaDbContext db, UserManager<ApplicationUser> users, IFileStorage files, string? password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Seed:DemoPassword is required when Seed:Demo is on.");
        }

        if (await db.Users.AnyAsync(u => u.Email!.EndsWith("@" + Domain), ct))
        {
            await AddMissingPhotosAsync(db, files, ct); // already seeded; data seeded before the photos existed gets them now
            return;
        }

        var medicines = await db.Medicines.Include(m => m.Category).Include(m => m.Ingredients)
            .ThenInclude(i => i.ActiveIngredient).ToListAsync(ct);
        var banned = await db.BannedSubstances.Select(b => b.ActiveIngredientId).ToListAsync(ct);
        medicines = medicines.Where(m => m.Ingredients.All(i => !banned.Contains(i.ActiveIngredientId))).ToList();
        var otc = medicines.Where(m => !m.Category!.RequiresPrescription).ToList();
        var prescription = medicines.Where(m => m.Category!.RequiresPrescription).ToList();
        var equipment = await db.EquipmentTypes.ToListAsync(ct);

        // ---------- People ----------
        var people = new List<(ApplicationUser User, Place Place)>();
        var used = new HashSet<string>();

        async Task<ApplicationUser> Person(string name, string email, Place place, string role, double joinedDaysAgo)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = name,
                TrustScore = Rng.Next(62, 98),
                CreatedAt = DaysAgo(joinedDaysAgo),
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", created.Errors.Select(e => e.Description)));
            }

            await users.AddToRoleAsync(user, Roles.DonorSeeker);
            if (role != Roles.DonorSeeker) await users.AddToRoleAsync(user, role);
            people.Add((user, place));
            return user;
        }

        string RandomName()
        {
            while (true)
            {
                var woman = Rng.Next(2) == 0;
                var name = $"{Pick(woman ? FirstWomen : FirstMen)} {Pick(LastNames)}";
                if (used.Add(name)) return name;
            }
        }

        var nasr = Places[0];
        // The four showcase accounts, one per role.
        var donor = await Person("أحمد سمير", $"donor@{Domain}", nasr, Roles.DonorSeeker, 40);
        var seeker = await Person("منى عادل", $"seeker@{Domain}", Places[1], Roles.DonorSeeker, 38);
        var doctor = await Person("د. هالة منصور", $"doctor@{Domain}", Places[2], Roles.Doctor, 45);
        var pharmacyUser = await Person("صيدلية الشفاء - مدينة نصر", $"pharmacy@{Domain}", nasr, Roles.Partner, 44);
        used.UnionWith(["أحمد سمير", "منى عادل"]);

        var crowd = new List<ApplicationUser>();
        for (var i = 1; i <= 42; i++)
        {
            var place = i <= 12 ? Places[Rng.Next(10)] : Pick(Places); // more people in Cairo and Giza
            crowd.Add(await Person(RandomName(), $"user{i:D2}@{Domain}", place, Roles.DonorSeeker, Rng.Next(3, 60)));
        }

        // A warned and a suspended account, so the admin's user list has every state.
        crowd[5].AccountStatus = AccountStatus.Warned;
        crowd[9].AccountStatus = AccountStatus.Suspended;

        Place PlaceOf(ApplicationUser u) => people.First(p => p.User.Id == u.Id).Place;

        // ---------- Doctors ----------
        var doctorSpecs = new (string Name, string Specialty, int Years, bool Verified)[]
        {
            ("د. كريم الشناوي", Specialties.Pediatrics, 12, true),
            ("د. ياسمين فؤاد", Specialties.Cardiology, 15, true),
            ("د. عمرو زكي", Specialties.Dermatology, 8, true),
            ("د. نورهان رشدي", Specialties.Gynecology, 10, true),
            ("د. مينا جرجس", Specialties.Neurology, 9, true),
            ("د. سلمى عزت", Specialties.Endocrinology, 7, true),
            ("د. حسام النجار", Specialties.Orthopedics, 14, true),
            ("د. ريهام الصاوي", Specialties.Ent, 6, false),
            ("د. طارق فتحي", Specialties.Psychiatry, 5, false),
        };
        var doctors = new List<ApplicationUser> { doctor };
        db.DoctorProfiles.Add(new DoctorProfile
        {
            UserId = doctor.Id, Specialty = Specialties.InternalMedicine, ExperienceYears = 11, IsVerified = true,
        });
        db.VerificationDocuments.Add(new VerificationDocument
        {
            UserId = doctor.Id, FileUrl = $"https://{Domain}/licenses/doctor.pdf", Status = VerificationStatus.Approved,
            ReviewedAt = DaysAgo(43), CreatedAt = DaysAgo(44),
        });
        var pendingDoctors = new List<ApplicationUser>();
        for (var i = 0; i < doctorSpecs.Length; i++)
        {
            var spec = doctorSpecs[i];
            var u = await Person(spec.Name, $"doctor{i + 1:D2}@{Domain}", Pick(Places.Take(14).ToList()),
                spec.Verified ? Roles.Doctor : Roles.DonorSeeker, Rng.Next(10, 50));
            db.DoctorProfiles.Add(new DoctorProfile
            {
                UserId = u.Id, Specialty = spec.Specialty, ExperienceYears = spec.Years, IsVerified = spec.Verified,
            });
            db.VerificationDocuments.Add(new VerificationDocument
            {
                UserId = u.Id,
                FileUrl = $"https://{Domain}/licenses/doctor{i + 1:D2}.pdf",
                Status = spec.Verified ? VerificationStatus.Approved : VerificationStatus.Pending,
                ReviewedAt = spec.Verified ? DaysAgo(Rng.Next(5, 9)) : null,
                CreatedAt = DaysAgo(spec.Verified ? 10 : Rng.Next(0, 3)),
            });
            if (spec.Verified) doctors.Add(u);
            else pendingDoctors.Add(u);
        }

        // ---------- Pharmacies and partners ----------
        var pharmacy = new PartnerProfile
        {
            UserId = pharmacyUser.Id, PartnerType = PartnerType.Pharmacy, Name = "صيدلية الشفاء - مدينة نصر",
            LocationLat = nasr.Lat, LocationLng = nasr.Lng, IsVerified = true,
        };
        db.PartnerProfiles.Add(pharmacy);
        db.VerificationDocuments.Add(new VerificationDocument
        {
            UserId = pharmacyUser.Id, FileUrl = $"https://{Domain}/licenses/pharmacy.pdf",
            Status = VerificationStatus.Approved, ReviewedAt = DaysAgo(42), CreatedAt = DaysAgo(43),
        });
        var partnerSpecs = new (string Name, PartnerType Type, int Place, bool Verified)[]
        {
            ("صيدلية النور - المعادي", PartnerType.Pharmacy, 1, true),
            ("صيدلية الحياة - سموحة", PartnerType.Pharmacy, 10, true),
            ("صيدلية الرحمة - المنصورة", PartnerType.Pharmacy, 16, true),
            ("جمعية الخير لرعاية المرضى", PartnerType.Charity, 7, true),
            ("صيدلية الأمل - أسيوط", PartnerType.Pharmacy, 31, false),
        };
        var partners = new List<PartnerProfile> { pharmacy };
        for (var i = 0; i < partnerSpecs.Length; i++)
        {
            var spec = partnerSpecs[i];
            var place = Places[spec.Place];
            var u = await Person(spec.Name, $"partner{i + 1:D2}@{Domain}", place,
                spec.Verified ? Roles.Partner : Roles.DonorSeeker, Rng.Next(10, 50));
            var profile = new PartnerProfile
            {
                UserId = u.Id, PartnerType = spec.Type, Name = spec.Name, LocationLat = place.Lat, LocationLng = place.Lng,
                IsVerified = spec.Verified,
            };
            db.PartnerProfiles.Add(profile);
            db.VerificationDocuments.Add(new VerificationDocument
            {
                UserId = u.Id,
                FileUrl = $"https://{Domain}/licenses/partner{i + 1:D2}.pdf",
                Status = spec.Verified ? VerificationStatus.Approved : VerificationStatus.Pending,
                ReviewedAt = spec.Verified ? DaysAgo(Rng.Next(5, 20)) : null,
                CreatedAt = DaysAgo(spec.Verified ? 21 : 1),
            });
            if (spec.Verified && spec.Type == PartnerType.Pharmacy) partners.Add(profile);
        }

        // A rejected request, so the history shows every outcome.
        db.VerificationDocuments.Add(new VerificationDocument
        {
            UserId = crowd[3].Id, FileUrl = $"https://{Domain}/licenses/unclear.jpg", Status = VerificationStatus.Rejected,
            RejectionReason = "الصورة مش واضحة. ارفع صورة أوضح لكارنيه النقابة.", ReviewedAt = DaysAgo(6), CreatedAt = DaysAgo(7),
        });
        await db.SaveChangesAsync(ct);

        // ---------- Health profiles, dependents ----------
        db.HealthProfiles.Add(new HealthProfile
        {
            UserId = seeker.Id, BloodType = "A+", ChronicConditions = "ضغط عالي من 3 سنين",
            CurrentMedications = "Concor 5 mg مرة في اليوم", IsPrivate = true,
        });
        db.HealthProfiles.Add(new HealthProfile { UserId = donor.Id, BloodType = "O-", IsPrivate = true });
        var son = new Dependent { UserId = seeker.Id, Name = "يوسف (ابني)" };
        var mother = new Dependent { UserId = seeker.Id, Name = "ماما" };
        db.Dependents.AddRange(son, mother);

        // ---------- Donation listings ----------
        var donors = new List<ApplicationUser> { donor };
        donors.AddRange(crowd.Take(28));
        var listings = new List<DonationListing>();

        DonationListing Listing(ApplicationUser owner, ListingStatus status, double daysAgo, Medicine? medicine = null,
            EquipmentType? item = null)
        {
            var place = PlaceOf(owner);
            var isMedicine = item is null;
            medicine ??= isMedicine ? Pick(otc) : null;
            var viaPharmacy = medicine?.Category?.RequiresPrescription == true;
            var partner = viaPharmacy ? partners.OrderBy(p =>
                Math.Abs(p.LocationLat!.Value - place.Lat) + Math.Abs(p.LocationLng!.Value - place.Lng)).First() : null;
            // Through a pharmacy a listing goes Available -> Reserved -> AwaitingVerification -> Completed.
            if (viaPharmacy && status is ListingStatus.Requested or ListingStatus.Paused) status = ListingStatus.Available;
            var listing = new DonationListing
            {
                DonorId = owner.Id,
                ListingType = isMedicine ? ListingType.Medicine : ListingType.Equipment,
                MedicineId = medicine?.Id,
                EquipmentTypeId = item?.Id,
                Quantity = isMedicine ? Rng.Next(1, 4) : 1,
                ExpiryDate = !isMedicine ? null
                    : status == ListingStatus.Expired ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-Rng.Next(3, 30)))
                    : DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(Rng.Next(3, 20))),
                Condition = isMedicine ? Pick(Conditions) : Pick(EquipmentConditions),
                Location = place.District,
                LocationLat = Jitter(place.Lat),
                LocationLng = Jitter(place.Lng),
                District = place.District,
                Governorate = place.Governorate,
                HandoverMethod = viaPharmacy ? HandoverMethod.PartnerPharmacy
                    : Rng.Next(3) == 0 ? HandoverMethod.Pickup : HandoverMethod.InPerson,
                PartnerId = partner?.Id,
                Status = status,
                IsPharmacyVerified = viaPharmacy && status == ListingStatus.Completed,
                CreatedAt = DaysAgo(daysAgo),
            };
            listings.Add(listing);
            db.DonationListings.Add(listing);
            return listing;
        }

        // The showcase donor: one of each state.
        var donorAvailable = Listing(donor, ListingStatus.Available, 2, otc.First(m => m.BrandName == "Panadol"));
        var donorRequested = Listing(donor, ListingStatus.Requested, 4, otc.First(m => m.BrandName == "Claritine"));
        var donorReserved = Listing(donor, ListingStatus.Reserved, 9, item: equipment.First(e => e.Name == "Wheelchair"));
        var donorCompleted = Listing(donor, ListingStatus.Completed, 25, otc.First(m => m.BrandName == "Controloc"));
        var donorPaused = Listing(donor, ListingStatus.Paused, 12, otc.First(m => m.BrandName == "Folic Acid"));
        Listing(donor, ListingStatus.Available, 3, prescription.First(m => m.BrandName == "Concor"));
        // Handovers waiting at the showcase pharmacy (it is the nearest to the showcase donor).
        Listing(donor, ListingStatus.Reserved, 6, prescription.First(m => m.BrandName == "Augmentin"));
        Listing(donor, ListingStatus.Reserved, 7, prescription.First(m => m.BrandName == "Lantus"));
        Listing(donor, ListingStatus.Reserved, 8, prescription.First(m => m.BrandName == "Glucophage"));

        // Everyone else: mostly available, with history behind it.
        for (var i = 0; i < 70; i++)
        {
            var owner = Pick(donors);
            var roll = Rng.NextDouble();
            var status = roll switch
            {
                < 0.58 => ListingStatus.Available,
                < 0.66 => ListingStatus.Requested,
                < 0.72 => ListingStatus.Reserved,
                < 0.92 => ListingStatus.Completed,
                < 0.96 => ListingStatus.Expired,
                _ => ListingStatus.Cancelled,
            };
            var days = status is ListingStatus.Completed or ListingStatus.Expired ? Rng.Next(10, 55) : Rng.Next(0, 20);
            if (Rng.NextDouble() < 0.2) Listing(owner, status, days, item: Pick(equipment));
            else Listing(owner, status, days, Rng.NextDouble() < 0.25 ? Pick(prescription) : null);
        }

        await db.SaveChangesAsync(ct);

        // Search shows a medicine only with two photos (the pack and the expiry label), so every one gets both.
        await AddMissingPhotosAsync(db, files, ct);

        // ---------- Requests, handovers and chats ----------
        var seekers = new List<ApplicationUser> { seeker };
        seekers.AddRange(crowd.Skip(20));

        async Task<DonationRequest> Request(DonationListing listing, ApplicationUser by, RequestStatus status, string message,
            int? dependentId = null)
        {
            var request = new DonationRequest
            {
                ListingId = listing.Id, SeekerId = by.Id, DependentId = dependentId, Quantity = 1, Message = message,
                Status = status, CreatedAt = listing.CreatedAt.AddHours(Rng.Next(2, 40)),
            };
            db.DonationRequests.Add(request);
            await db.SaveChangesAsync(ct);
            return request;
        }

        async Task Chat(DonationRequest request, ApplicationUser listingOwner, params (bool FromSeeker, string Text)[] lines)
        {
            var thread = new ChatThread { DonationRequestId = request.Id, CreatedAt = request.CreatedAt.AddHours(1) };
            db.ChatThreads.Add(thread);
            await db.SaveChangesAsync(ct);
            var at = thread.CreatedAt;
            foreach (var (fromSeeker, text) in lines)
            {
                at = at.AddMinutes(Rng.Next(3, 90));
                db.ChatMessages.Add(new ChatMessage
                {
                    ThreadId = thread.Id, SenderId = fromSeeker ? request.SeekerId : listingOwner.Id, Content = text, SentAt = at,
                });
            }
        }

        string[] asks =
        [
            "محتاجه لماما، الدكتور كاتبهولها ومش لاقيينه في الصيدليات اللي جنبنا.", "ممكن لو لسه متاح؟ أقدر أجي أستلم النهارده.",
            "ده هيفرق معايا جدًا، ربنا يجازيك خير.", "محتاجه لابني، هو عنده 7 سنين.", "أنا قريب منك، أقدر أستلم في أي وقت يناسبك.",
        ];

        foreach (var listing in listings)
        {
            var owner = people.First(p => p.User.Id == listing.DonorId).User;
            var candidates = seekers.Where(s => s.Id != owner.Id).ToList();
            switch (listing.Status)
            {
                case ListingStatus.Requested:
                {
                    var by = listing == donorRequested ? seeker : Pick(candidates);
                    await Request(listing, by, RequestStatus.Pending, Pick(asks), by == seeker ? son.Id : null);
                    if (Rng.Next(2) == 0)
                    {
                        var other = Pick(candidates.Where(c => c.Id != by.Id).ToList());
                        await Request(listing, other, RequestStatus.Pending, Pick(asks));
                    }

                    break;
                }

                case ListingStatus.Reserved:
                {
                    var by = listing == donorReserved ? seeker : Pick(candidates);
                    var request = await Request(listing, by, RequestStatus.Accepted, Pick(asks), by == seeker ? mother.Id : null);
                    listing.HandoverCode = Code();
                    listing.ReservedAt = request.CreatedAt.AddHours(3);
                    await Chat(request, owner,
                        (true, "السلام عليكم، شكرًا إنك قبلت الطلب."),
                        (false, "وعليكم السلام، تحت أمرك. أنا فاضي بكرة بعد العصر."),
                        (true, "تمام جدًا، هكون عندك الساعة 5 إن شاء الله."),
                        (false, "ماشي، ولما توصل كلمني على الشات هنا وقولي الكود."));
                    break;
                }

                case ListingStatus.Completed:
                {
                    var by = Pick(candidates);
                    var request = await Request(listing, by, RequestStatus.Accepted, Pick(asks));
                    if (Rng.Next(3) == 0) await Request(listing, Pick(candidates.Where(c => c.Id != by.Id).ToList()), RequestStatus.Declined, Pick(asks));
                    await Chat(request, owner,
                        (true, "استلمت، ربنا يباركلك."),
                        (false, "ألف سلامة إن شاء الله."));
                    db.Reviews.Add(new Review
                    {
                        ReviewerId = by.Id, RevieweeId = owner.Id, Rating = Rng.Next(4, 6), CreatedAt = request.CreatedAt.AddDays(1),
                    });
                    break;
                }
            }
        }

        // Half the pharmacy handovers are already received and checked by the pharmacy, waiting for the seeker's code.
        var atPharmacy = listings.Where(l => l.HandoverMethod == HandoverMethod.PartnerPharmacy && l.Status == ListingStatus.Reserved).ToList();
        for (var i = 0; i < atPharmacy.Count; i += 2)
        {
            atPharmacy[i].Status = ListingStatus.AwaitingVerification;
            atPharmacy[i].IsPharmacyVerified = true;
        }

        await db.SaveChangesAsync(ct);

        // ---------- Shortages (the heatmap) ----------
        var shortageWeights = new Dictionary<string, int>
        {
            ["Cairo"] = 14, ["Giza"] = 10, ["Alexandria"] = 9, ["Dakahlia"] = 7, ["Asyut"] = 6, ["Sharqia"] = 5,
            ["Gharbia"] = 5, ["Minya"] = 4, ["Sohag"] = 4, ["Qalyubia"] = 3, ["Beheira"] = 3, ["Aswan"] = 2,
        };
        var scarce = medicines.Where(m => m.BrandName is "Lantus" or "Concor" or "Augmentin" or "Glucophage" or "Norvasc" or "Zithromax").ToList();
        var needSeekers = new List<ApplicationUser>(crowd) { seeker };
        var taken = new HashSet<(string, int)>();
        foreach (var (gov, count) in shortageWeights)
        {
            var place = Places.First(p => p.Governorate == gov);
            for (var i = 0; i < count; i++)
            {
                var who = gov == "Cairo" ? Pick(needSeekers) : Pick(crowd); // the seeker lives in Cairo
                var medicine = Pick(scarce);
                if (!taken.Add((who.Id, medicine.Id))) continue;
                var located = Rng.Next(2) == 0;
                db.MedicineNeeds.Add(new MedicineNeed
                {
                    SeekerId = who.Id,
                    MedicineId = medicine.Id,
                    Urgency = Rng.NextDouble() switch { < 0.6 => NeedUrgency.Normal, < 0.9 => NeedUrgency.Urgent, _ => NeedUrgency.Critical },
                    LocationLat = located ? Jitter(place.Lat) : null,
                    LocationLng = located ? Jitter(place.Lng) : null,
                    RadiusKm = located ? 25 : null,
                    Governorate = gov,
                    Status = Rng.NextDouble() < 0.8 ? NeedStatus.Active : NeedStatus.Fulfilled,
                    CreatedAt = DaysAgo(Rng.Next(0, 30)),
                });
            }
        }

        await db.SaveChangesAsync(ct);

        // ---------- Blood ----------
        var bloodPeople = new List<ApplicationUser> { donor };
        bloodPeople.AddRange(crowd.Take(34));
        foreach (var u in bloodPeople)
        {
            var place = PlaceOf(u);
            db.BloodDonors.Add(new BloodDonor
            {
                UserId = u.Id,
                BloodType = u == donor ? "O-" : Pick(BloodGroups.All),
                Governorate = place.Governorate,
                LocationLat = Jitter(place.Lat),
                LocationLng = Jitter(place.Lng),
                IsAvailable = Rng.NextDouble() < 0.85,
                LastDonationDate = Rng.Next(3) == 0 ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-Rng.Next(30, 200))) : null,
                CreatedAt = DaysAgo(Rng.Next(1, 40)),
            });
        }

        var bloodRequests = new List<BloodRequest>();
        for (var i = 0; i < 12; i++)
        {
            var hospital = i == 0 ? Hospitals[0] : Pick(Hospitals);
            var open = i < 7;
            var request = new BloodRequest
            {
                RequesterId = i == 0 ? seeker.Id : Pick(crowd).Id,
                BloodType = i == 0 ? "O-" : Pick(BloodGroups.All),
                Units = Rng.Next(1, 4),
                HospitalName = hospital.Hospital,
                Governorate = hospital.Governorate,
                LocationLat = hospital.Lat,
                LocationLng = hospital.Lng,
                RadiusKm = 25,
                Urgency = i < 3 ? NeedUrgency.Critical : Rng.Next(2) == 0 ? NeedUrgency.Urgent : NeedUrgency.Normal,
                Note = i == 0 ? "عملية قلب مفتوح لوالدي يوم الخميس. بنك الدم في الدور الأرضي." : "اسأل في استقبال بنك الدم باسم المريض.",
                Status = open ? BloodRequestStatus.Open : Rng.Next(4) == 0 ? BloodRequestStatus.Cancelled : BloodRequestStatus.Fulfilled,
                AlertedDonors = Rng.Next(3, 15),
                CreatedAt = open ? DaysAgo(Rng.Next(0, 3)) : DaysAgo(Rng.Next(5, 40)),
            };
            if (!open) request.ClosedAt = request.CreatedAt.AddDays(1);
            db.BloodRequests.Add(request);
            bloodRequests.Add(request);
        }

        await db.SaveChangesAsync(ct);
        foreach (var request in bloodRequests)
        {
            var responders = bloodPeople.Where(p => p.Id != request.RequesterId).OrderBy(_ => Rng.Next()).Take(Rng.Next(0, 4)).ToList();
            if (request == bloodRequests[0] && !responders.Contains(donor)) responders.Add(donor);
            foreach (var r in responders)
            {
                db.BloodResponses.Add(new BloodResponse
                {
                    BloodRequestId = request.Id, DonorUserId = r.Id, Message = "أنا جاهز أتبرع، هكون هناك خلال ساعة.",
                    CreatedAt = request.CreatedAt.AddHours(Rng.Next(1, 12)),
                });
            }
        }

        // ---------- Questions and sessions ----------
        var questions = new (string Specialty, string Title, string Symptoms, string? Answer)[]
        {
            (Specialties.InternalMedicine, "صداع مستمر من أسبوع", "صداع في الجبهة بيزيد آخر اليوم، ومفيش حرارة. باخد مسكن وبيروح ويرجع.", null),
            (Specialties.InternalMedicine, "حموضة بعد الأكل", "حرقان في المعدة بعد الأكل بنص ساعة، خصوصًا بالليل.", null),
            (Specialties.InternalMedicine, "دوخة الصبح", "دوخة خفيفة لما بقوم من النوم، وضغطي كان 100 على 60.", "غالبًا ده هبوط في الضغط مع القيام. اشرب مية كتير، قوم من السرير على مرحلتين، وقيس الضغط الصبح وبالليل أسبوع وابعتلي القراءات."),
            (Specialties.Pediatrics, "حرارة عند طفل 4 سنين", "حرارة 38.5 من امبارح مع كحة خفيفة، بياكل كويس.", "اديله خافض حرارة حسب الوزن كل 6 ساعات، ومية كتير. لو الحرارة كملت 3 أيام أو لقيت نهجان، اكشف على طول."),
            (Specialties.Dermatology, "حبوب في الوش", "حبوب صغيرة في الخد والجبهة من شهرين، بتزيد مع الحر.", "ده غالبًا حب شباب خفيف. اغسل وشك مرتين بغسول لطيف، وابعد عن الكريمات التقيلة. لو مفيش تحسن في 6 أسابيع نحجز جلسة."),
            (Specialties.Cardiology, "خفقان مع الطلوع على السلم", "قلبي بيدق بسرعة لما بطلع دورين، ومفيش ألم في الصدر.", null),
            (Specialties.Endocrinology, "السكر صايم 140", "قست السكر صايم 3 أيام وكان بين 130 و140.", "الأرقام دي محتاجة متابعة. اعمل تحليل سكر تراكمي، ونظم الأكل وامشي نص ساعة يوميًا، ونشوف النتيجة سوا."),
            (Specialties.Pediatrics, "طفح جلدي عند رضيع", "طفح أحمر في منطقة الحفاضة من 3 أيام.", null),
        };
        var specialtyDoctor = new Dictionary<string, ApplicationUser>();
        var profiles = await db.DoctorProfiles.Where(p => p.IsVerified).ToListAsync(ct);
        foreach (var p in profiles) specialtyDoctor[p.Specialty] = doctors.First(d => d.Id == p.UserId);

        var consultations = new List<Consultation>();
        for (var i = 0; i < questions.Length; i++)
        {
            var q = questions[i];
            var patient = i % 3 == 0 ? seeker : Pick(crowd);
            var answered = q.Answer is not null;
            var c = new Consultation
            {
                PatientId = patient.Id,
                DependentId = patient == seeker && q.Specialty == Specialties.Pediatrics ? son.Id : null,
                Kind = ConsultationKind.Question,
                Specialty = q.Specialty,
                Title = q.Title,
                Symptoms = q.Symptoms,
                IsAnonymous = Rng.Next(4) == 0,
                Status = answered ? (i % 2 == 0 ? ConsultationStatus.Closed : ConsultationStatus.Answered) : ConsultationStatus.Open,
                DoctorId = answered ? specialtyDoctor[q.Specialty].Id : null,
                CreatedAt = answered ? DaysAgo(Rng.Next(4, 20)) : DaysAgo(Rng.NextDouble() * 2),
                ShareHealthProfile = patient == seeker,
            };
            if (c.Status == ConsultationStatus.Closed) c.ClosedAt = c.CreatedAt.AddDays(2);
            db.Consultations.Add(c);
            consultations.Add(c);
        }

        await db.SaveChangesAsync(ct);
        for (var i = 0; i < questions.Length; i++)
        {
            var c = consultations[i];
            if (questions[i].Answer is not { } answer) continue;
            db.ConsultationAnswers.Add(new ConsultationAnswer
            {
                ConsultationId = c.Id, DoctorId = c.DoctorId!, Content = answer, CreatedAt = c.CreatedAt.AddHours(Rng.Next(2, 20)),
            });
            if (c.Status == ConsultationStatus.Closed)
            {
                db.Reviews.Add(new Review
                {
                    ReviewerId = c.PatientId, RevieweeId = c.DoctorId!, Rating = 5, ConsultationId = c.Id, CreatedAt = c.ClosedAt!.Value,
                });
            }
        }

        // The showcase doctor's calendar: free slots next week, two booked, two done.
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var slots = new List<AvailabilitySlot>();
        for (var day = -6; day <= 8; day++)
        {
            if (day == 0) continue;
            foreach (var hour in new[] { 15, 16, 17 })
            {
                var start = tomorrow.AddDays(day - 1).AddHours(hour); // 17:00-19:00 Cairo time
                slots.Add(new AvailabilitySlot { DoctorId = doctor.Id, StartsAt = start, EndsAt = start.AddMinutes(30), CreatedAt = DaysAgo(14) });
            }
        }

        foreach (var other in doctors.Skip(1))
        {
            for (var day = 1; day <= 5; day += 2)
            {
                var start = tomorrow.AddDays(day).AddHours(16);
                slots.Add(new AvailabilitySlot { DoctorId = other.Id, StartsAt = start, EndsAt = start.AddMinutes(30), CreatedAt = DaysAgo(7) });
            }
        }

        db.AvailabilitySlots.AddRange(slots);
        await db.SaveChangesAsync(ct);

        var mine = slots.Where(s => s.DoctorId == doctor.Id).OrderBy(s => s.StartsAt).ToList();
        var bookings = new (AvailabilitySlot Slot, ApplicationUser Patient, string Title, ConsultationStatus Status, string? Summary)[]
        {
            (mine.First(s => s.StartsAt < DateTime.UtcNow.AddDays(-4)), crowd[22], "متابعة ضغط", ConsultationStatus.Completed,
                "الضغط مستقر على العلاج. نكمّل نفس الجرعة ونقيس أسبوعيًا، ومتابعة بعد شهر."),
            (mine.First(s => s.StartsAt < DateTime.UtcNow.AddDays(-2) && s.StartsAt > DateTime.UtcNow.AddDays(-4)), crowd[24], "تعب عام وإرهاق", ConsultationStatus.Completed,
                "مطلوب صورة دم كاملة ومخزون حديد. لحد النتيجة: نوم كفاية وأكل فيه حديد."),
            (mine.First(s => s.StartsAt > DateTime.UtcNow.AddDays(1)), seeker, "متابعة الضغط مع الدكتورة", ConsultationStatus.Booked, null),
            (mine.Last(s => s.StartsAt > DateTime.UtcNow.AddDays(2)), crowd[26], "سؤال عن نتيجة تحليل", ConsultationStatus.Booked, null),
        };
        foreach (var (slot, patient, title, status, summary) in bookings)
        {
            slot.IsBooked = true;
            var c = new Consultation
            {
                PatientId = patient.Id, Kind = ConsultationKind.Session, Specialty = Specialties.InternalMedicine, Title = title,
                Symptoms = "حجز جلسة متابعة.", Status = status, DoctorId = doctor.Id, SlotId = slot.Id, ScheduledAt = slot.StartsAt,
                CreatedAt = slot.StartsAt.AddDays(-3), ClosedAt = status == ConsultationStatus.Completed ? slot.EndsAt : null,
                Summary = summary, ShareHealthProfile = patient == seeker,
            };
            db.Consultations.Add(c);
            await db.SaveChangesAsync(ct);
            if (status == ConsultationStatus.Completed)
            {
                db.Reviews.Add(new Review { ReviewerId = patient.Id, RevieweeId = doctor.Id, Rating = Rng.Next(4, 6), ConsultationId = c.Id, CreatedAt = slot.EndsAt });
            }
        }

        // Ratings for the other doctors. A rating counts only through a closed consultation, so each
        // verified doctor gets a few short answered questions that the patient closed and rated.
        var quick = new (string Title, string Symptoms, string Answer)[]
        {
            ("استفسار عن جرعة", "عايز أتأكد من مواعيد الدوا قبل الأكل ولا بعده.", "خده بعد الأكل بنص ساعة، ولو حسيت بأي حموضة كلمني."),
            ("متابعة بعد العلاج", "خلصت الكورس والأعراض خفت جدًا.", "كويس جدًا. كمّل على النظام ده ولو رجعت الأعراض نتابع."),
            ("سؤال عن نتيجة تحليل", "النتيجة فيها رقم أعلى شوية من الطبيعي.", "الفرق بسيط ومش مقلق. نعيد التحليل بعد شهر."),
            ("ألم خفيف مستمر", "ألم خفيف من أسبوع ومش بيزيد.", "ريّح وتابع الألم يومين. لو زاد أو جه معاه سخونية احجز جلسة."),
        };
        foreach (var p in profiles.Where(p => p.UserId != doctor.Id))
        {
            for (var i = 0; i < Rng.Next(2, 5); i++)
            {
                var (title, symptoms, answer) = quick[Rng.Next(quick.Length)];
                var patient = Pick(crowd);
                var created = DaysAgo(Rng.Next(6, 40));
                var c = new Consultation
                {
                    PatientId = patient.Id, Kind = ConsultationKind.Question, Specialty = p.Specialty, Title = title, Symptoms = symptoms,
                    Status = ConsultationStatus.Closed, DoctorId = p.UserId, CreatedAt = created, ClosedAt = created.AddDays(1),
                };
                db.Consultations.Add(c);
                await db.SaveChangesAsync(ct);
                db.ConsultationAnswers.Add(new ConsultationAnswer { ConsultationId = c.Id, DoctorId = p.UserId, Content = answer, CreatedAt = created.AddHours(Rng.Next(2, 12)) });
                db.Reviews.Add(new Review { ReviewerId = patient.Id, RevieweeId = p.UserId, Rating = Rng.Next(10) < 8 ? 5 : 4, ConsultationId = c.Id, CreatedAt = c.ClosedAt.Value });
            }
        }

        // ---------- Reports for the admin ----------
        var suspicious = listings.First(l => l.Status == ListingStatus.Available && l.DonorId != donor.Id);
        var upheld = new Report { ReporterId = crowd[31].Id, TargetType = ReportTargetType.User, TargetId = crowd[9].Id, Reason = "بيطلب فلوس مقابل الدوا في الشات.", Status = ReportStatus.Upheld, CreatedAt = DaysAgo(8) };
        db.Reports.AddRange(
            upheld,
            new Report { ReporterId = crowd[30].Id, TargetType = ReportTargetType.Listing, TargetId = suspicious.Id.ToString(), Reason = "الصور شكلها مش حقيقية والتاريخ مش باين.", Status = ReportStatus.Open, CreatedAt = DaysAgo(1) },
            new Report { ReporterId = seeker.Id, TargetType = ReportTargetType.User, TargetId = crowd[5].Id, Reason = "مجاش في الميعاد مرتين ومش بيرد.", Status = ReportStatus.Open, CreatedAt = DaysAgo(2) },
            new Report { ReporterId = crowd[33].Id, TargetType = ReportTargetType.Question, TargetId = consultations[1].Id.ToString(), Reason = "فيه رقم تليفون في السؤال.", Status = ReportStatus.Dismissed, CreatedAt = DaysAgo(5) });

        // ---------- Notifications for the showcase accounts ----------
        void Notify(ApplicationUser u, NotificationType type, string title, string body, string? link, double hoursAgo, bool read = false) =>
            db.Notifications.Add(new Notification
            {
                UserId = u.Id, Type = type, Title = title, Body = body, Link = link, IsRead = read,
                CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo), ReadAt = read ? DateTime.UtcNow.AddHours(-hoursAgo + 1) : null,
            });

        Notify(donor, NotificationType.RequestReceived, "طلب جديد على Claritine", "منى عادل طلبت التبرع بتاعك.", $"/listings/{donorRequested.Id}/requests", 3);
        Notify(donor, NotificationType.BloodRequestNearby, "حد محتاج دم O- قريب منك", "مستشفى القصر العيني، حالة حرجة.", $"/blood/requests/{bloodRequests[0].Id}", 6);
        Notify(donor, NotificationType.General, "اتسلم التبرع", "Controloc وصل لصاحبه. شكرًا ليك.", $"/listings/{donorCompleted.Id}", 400, read: true);
        Notify(seeker, NotificationType.RequestAccepted, "طلبك اتقبل", "أحمد سمير قبل طلب الكرسي المتحرك. افتح الشات واتفقوا على ميعاد.", $"/listings/{donorReserved.Id}", 20);
        Notify(seeker, NotificationType.SessionBooked, "جلستك اتحجزت", "مع د. هالة منصور.", null, 30);
        Notify(seeker, NotificationType.BloodResponseReceived, "متبرع جاهز", "متبرع O- رد على طلب الدم بتاعك.", $"/blood/requests/{bloodRequests[0].Id}", 4);
        Notify(doctor, NotificationType.General, "أسئلة مستنياك", "فيه أسئلة جديدة في الباطنة.", "/doctor", 2);
        Notify(pharmacyUser, NotificationType.General, "تبرعات جاية للصيدلية", "فيه أدوية روشتة مستنية تتأكد منها.", "/partner", 5);

        await db.SaveChangesAsync(ct); // gives the upheld report its id for the audit entry

        // ---------- Admin history ----------
        var admin = (await users.GetUsersInRoleAsync(Roles.Admin)).FirstOrDefault();
        if (admin is not null)
        {
            foreach (var p in profiles.Take(5))
            {
                db.AuditLogs.Add(new AuditLog { UserId = admin.Id, Action = "Verification:Approve", EntityType = "DoctorProfile", EntityId = p.Id.ToString(), Timestamp = DaysAgo(Rng.Next(5, 20)) });
            }

            db.AuditLogs.Add(new AuditLog { UserId = admin.Id, Action = "Report:Uphold", EntityType = "Report", EntityId = upheld.Id.ToString(), Timestamp = DaysAgo(7) });
            db.AuditLogs.Add(new AuditLog { UserId = admin.Id, Action = "User:Suspend", EntityType = "ApplicationUser", EntityId = crowd[9].Id, Timestamp = DaysAgo(7) });
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Gives every demo medicine listing without photos its pack and expiry-label pictures.</summary>
    private static async Task AddMissingPhotosAsync(ShefaaDbContext db, IFileStorage files, CancellationToken ct)
    {
        var bare = await db.DonationListings
            .Include(l => l.Medicine).ThenInclude(m => m!.Category)
            .Include(l => l.Medicine).ThenInclude(m => m!.Ingredients).ThenInclude(i => i.ActiveIngredient)
            .Where(l => l.ListingType == ListingType.Medicine && l.ExpiryDate != null && !l.Images.Any())
            .Where(l => db.Users.Any(u => u.Id == l.DonorId && u.Email!.EndsWith("@" + Domain)))
            .ToListAsync(ct);

        foreach (var l in bare)
        {
            db.ListingImages.Add(new ListingImage { ListingId = l.Id, ImageType = ListingImageType.Pack, FileUrl = await SaveSvg(DemoPhotos.Pack(l.Medicine!, l.Id)) });
            db.ListingImages.Add(new ListingImage { ListingId = l.Id, ImageType = ListingImageType.ExpiryLabel, FileUrl = await SaveSvg(DemoPhotos.ExpiryLabel(l.ExpiryDate!.Value, l.Id)) });
        }

        await db.SaveChangesAsync(ct);

        async Task<string> SaveSvg(string svg)
        {
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(svg));
            return await files.SaveAsync(stream, ".svg", ct);
        }
    }
}
