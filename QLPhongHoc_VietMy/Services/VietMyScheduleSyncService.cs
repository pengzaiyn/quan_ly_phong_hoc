using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Services;

public sealed class VietMySyncResult
{
    public int DatesSynced { get; set; }
    public int RecordsAdded { get; set; }
    public int NewRoomsAdded { get; set; }
    public int RoomsSkipped { get; set; }
    public List<string> AddedRoomCodes { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public sealed class VietMyScheduleSyncService
{
    private const string DefaultApiBaseUrl = "https://script.google.com/macros/s/AKfycbzVsNkv664Z1M9cM87C6nn3yRNvGEdKa5MJNHHF_GroYtea2TAd_JzPpK7yu072V-eVyA/exec";

    private readonly HttpClient _http;
    private readonly ApplicationDbContext _db;
    private readonly string _apiBaseUrl;

    public VietMyScheduleSyncService(HttpClient http, ApplicationDbContext db, IConfiguration config)
    {
        _http = http;
        _db = db;
        var configured = config["VietMyScheduleApi:BaseUrl"];
        _apiBaseUrl = string.IsNullOrWhiteSpace(configured) ? DefaultApiBaseUrl : configured.Trim();
    }

    public async Task<VietMySyncResult> SyncWindowAsync(int? actorId = null, CancellationToken ct = default)
    {
        var result = new VietMySyncResult();
        var today = DateTime.Today;
        var dates = new List<DateTime>();
        for (var offset = -5; offset <= 1; offset++)
        {
            var d = today.AddDays(offset).Date;
            if (d.DayOfWeek != DayOfWeek.Sunday)
                dates.Add(d);
        }

        var roomCache = await LoadRoomCacheAsync(ct);
        foreach (var d in dates)
        {
            var dayResult = await SyncSingleDateInternalAsync(d, actorId, roomCache, ct);
            result.DatesSynced += dayResult.DatesSynced;
            result.RecordsAdded += dayResult.RecordsAdded;
            result.NewRoomsAdded += dayResult.NewRoomsAdded;
            result.Errors.AddRange(dayResult.Errors);
        }

        return result;
    }

    public async Task<VietMySyncResult> SyncDateAsync(DateTime date, int? actorId = null, CancellationToken ct = default)
    {
        var roomCache = await LoadRoomCacheAsync(ct);
        return await SyncSingleDateInternalAsync(date.Date, actorId, roomCache, ct);
    }

    public async Task<VietMySyncResult> SyncRoomsOnlyAsync(CancellationToken ct = default)
    {
        var result = new VietMySyncResult();
        var today = DateTime.Today;
        var dates = new List<DateTime>();
        for (var offset = -5; offset <= 1; offset++)
        {
            var d = today.AddDays(offset).Date;
            if (d.DayOfWeek != DayOfWeek.Sunday)
                dates.Add(d);
        }

        var roomCache = await LoadRoomCacheAsync(ct);
        var existingRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var d in dates)
        {
            var dateParam = d.ToString("dd/MM/yyyy");
            var url = $"{_apiBaseUrl}?date={Uri.EscapeDataString(dateParam)}";

            VietMyApiPayload? payload;
            try
            {
                using var resp = await _http.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    result.Errors.Add($"Ngày {dateParam}: HTTP {(int)resp.StatusCode}");
                    continue;
                }
                var json = await resp.Content.ReadAsStringAsync(ct);
                payload = JsonSerializer.Deserialize<VietMyApiPayload>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Ngày {dateParam}: {ex.Message}");
                continue;
            }

            result.DatesSynced++;
            if (payload?.Schedule == null || payload.Schedule.Count == 0)
                continue;

            foreach (var raw in payload.Schedule)
            {
                var rawRoom = (raw.Phong ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(rawRoom))
                    continue;

                var roomKey = CanonicalRoomKey(rawRoom);
                if (ShouldIgnoreRoomKey(roomKey))
                    continue;

                if (roomCache.ContainsKey(roomKey))
                {
                    existingRoomKeys.Add(roomKey);
                    continue;
                }

                var maPhong = Truncate(rawRoom, 50);
                var existsByCode = await _db.PhongHocs.FirstOrDefaultAsync(p => p.MaPhong == maPhong, ct);
                if (existsByCode != null)
                {
                    roomCache[roomKey] = existsByCode;
                    existingRoomKeys.Add(roomKey);
                    continue;
                }

                var coSo = NormalizeCampus((raw.Coso ?? string.Empty).Trim(), rawRoom);
                var room = new PhongHoc
                {
                    MaPhong = maPhong,
                    TenPhong = Truncate(BuildRoomDisplayName(maPhong, coSo), 120),
                    CoSo = coSo,
                    LoaiPhong = DetectRoomType(maPhong, coSo),
                    SucChua = DetectCapacity(maPhong, coSo),
                    TrangThai = "HoatDong",
                    MoTa = coSo == "Dinhle" ? "Cơ sở Đinh lê" : $"Cơ sở {coSo}"
                };

                _db.PhongHocs.Add(room);
                await _db.SaveChangesAsync(ct);
                roomCache[roomKey] = room;
                result.NewRoomsAdded++;
                result.AddedRoomCodes.Add(maPhong);
            }
        }

        result.RoomsSkipped = existingRoomKeys.Count;
        return result;
    }

    public async Task EnsureRecentSyncedAsync(CancellationToken ct = default)
    {
        try
        {
            var today = DateTime.Today;
            var checkDate = today.DayOfWeek == DayOfWeek.Sunday ? today.AddDays(1) : today;
            var hasToday = await _db.LichPhongs.AnyAsync(l => l.NgayHoc == checkDate, ct);
            if (!hasToday)
                await SyncWindowAsync(null, ct);
        }
        catch
        {
        }
    }

    private async Task<Dictionary<string, PhongHoc>> LoadRoomCacheAsync(CancellationToken ct)
    {
        var rooms = await _db.PhongHocs.ToListAsync(ct);
        var map = new Dictionary<string, PhongHoc>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rooms)
        {
            var key = CanonicalRoomKey(r.MaPhong);
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
                map[key] = r;
        }
        return map;
    }

    private async Task<VietMySyncResult> SyncSingleDateInternalAsync(
        DateTime date,
        int? actorId,
        Dictionary<string, PhongHoc> roomCache,
        CancellationToken ct)
    {
        var result = new VietMySyncResult();
        var dateParam = date.ToString("dd/MM/yyyy");
        var url = $"{_apiBaseUrl}?date={Uri.EscapeDataString(dateParam)}";

        VietMyApiPayload? payload;
        try
        {
            using var resp = await _http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode)
            {
                result.Errors.Add($"Ngày {dateParam}: HTTP {(int)resp.StatusCode}");
                return result;
            }
            var json = await resp.Content.ReadAsStringAsync(ct);
            payload = JsonSerializer.Deserialize<VietMyApiPayload>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Ngày {dateParam}: {ex.Message}");
            return result;
        }

        if (payload?.Schedule == null || payload.Schedule.Count == 0)
            return result;

        var newEntities = new List<LichPhong>();
        var dedupKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in payload.Schedule)
        {
            var rawRoom = (raw.Phong ?? string.Empty).Trim();
            var rawCampus = (raw.Coso ?? string.Empty).Trim();
            var rawSubject = (raw.Mon ?? string.Empty).Trim();
            var rawClass = (raw.Lop ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(rawRoom) || string.IsNullOrEmpty(rawSubject))
                continue;

            var roomKey = CanonicalRoomKey(rawRoom);
            if (ShouldIgnoreRoomKey(roomKey))
                continue;

            var coSo = NormalizeCampus(rawCampus, rawRoom);
            if (!roomCache.TryGetValue(roomKey, out var room))
            {
                var maPhong = Truncate(rawRoom, 50);
                room = new PhongHoc
                {
                    MaPhong = maPhong,
                    TenPhong = Truncate(BuildRoomDisplayName(maPhong, coSo), 120),
                    CoSo = coSo,
                    LoaiPhong = DetectRoomType(maPhong, coSo),
                    SucChua = DetectCapacity(maPhong, coSo),
                    TrangThai = "HoatDong",
                    MoTa = coSo == "Dinhle" ? "Cơ sở Đinh lê" : $"Cơ sở {coSo}"
                };
                _db.PhongHocs.Add(room);
                await _db.SaveChangesAsync(ct);
                roomCache[roomKey] = room;
                result.NewRoomsAdded++;
            }

            if (!TryParseTimeRange(raw.Gio, raw.Buoi, out var start, out var end))
                continue;

            var buoi = NormalizeBuoi(raw.Buoi, start);
            var gv = Truncate(string.IsNullOrWhiteSpace(raw.Gv) ? "Đang cập nhật" : raw.Gv.Trim(), 120);
            var tenLop = Truncate(string.IsNullOrWhiteSpace(rawClass) ? "Đang cập nhật" : rawClass, 150);
            var monHoc = Truncate(rawSubject, 200);
            var ghiChu = string.IsNullOrWhiteSpace(raw.Note) ? null : Truncate(raw.Note.Trim(), 500);

            var dedup = $"{room.Id}|{start}|{end}|{tenLop}|{monHoc}";
            if (!dedupKeys.Add(dedup))
                continue;

            newEntities.Add(new LichPhong
            {
                PhongHocId = room.Id,
                DangKyPhongId = null,
                TenGiangVien = gv,
                NgayHoc = date.Date,
                Buoi = buoi,
                GioBatDau = start,
                GioKetThuc = end,
                TenLop = tenLop,
                MonHoc = monHoc,
                GhiChu = ghiChu,
                NguoiTaoId = actorId,
                NgayTao = DateTime.Now
            });
        }

        if (newEntities.Count == 0)
            return result;

        var existingFixed = await _db.LichPhongs
            .Where(l => l.NgayHoc == date.Date && l.DangKyPhongId == null)
            .ToListAsync(ct);

        if (existingFixed.Count > 0)
            _db.LichPhongs.RemoveRange(existingFixed);

        _db.LichPhongs.AddRange(newEntities);
        await _db.SaveChangesAsync(ct);

        await EnsureLecturersExistAsync(newEntities.Select(e => e.TenGiangVien), ct);

        result.DatesSynced = 1;
        result.RecordsAdded = newEntities.Count;
        return result;
    }

    private async Task EnsureLecturersExistAsync(IEnumerable<string> rawNames, CancellationToken ct)
    {
        var existingUsers = await _db.NguoiDungs
            .Select(u => new { u.MaSo, u.HoTen, u.Email })
            .ToListAsync(ct);

        var knownNameKeys = new HashSet<string>(
            existingUsers.Select(u => NormalizeLecturerKey(u.HoTen)),
            StringComparer.OrdinalIgnoreCase);

        var usedEmails = new HashSet<string>(
            existingUsers.Select(u => u.Email.ToLowerInvariant()),
            StringComparer.OrdinalIgnoreCase);

        var nextNum = 1;
        foreach (var u in existingUsers)
        {
            var m = Regex.Match(u.MaSo ?? string.Empty, @"^GV(\d+)$", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n >= nextNum)
                nextNum = n + 1;
        }

        var toAdd = new List<NguoiDung>();
        foreach (var raw in rawNames)
        {
            var clean = Regex.Replace((raw ?? string.Empty).Trim(), @"\s+", " ").Normalize(NormalizationForm.FormC);
            if (string.IsNullOrEmpty(clean)) continue;

            clean = Regex.Replace(clean, @"^(cô|thầy)\s+", string.Empty, RegexOptions.IgnoreCase).Trim();
            if (string.IsNullOrEmpty(clean)) continue;

            var low = clean.ToLowerInvariant();
            if (low is "đang cập nhật" or "nghỉ" or "chưa có gv")
                continue;

            if (clean.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 2)
                continue;

            var key = NormalizeLecturerKey(clean);
            if (!knownNameKeys.Add(key))
                continue;

            var slugBase = ToEmailSlug(clean);
            if (string.IsNullOrEmpty(slugBase)) slugBase = $"gv{nextNum:D3}";
            var slug = slugBase;
            var suffix = 2;
            while (!usedEmails.Add($"{slug}@caodangvietmy.edu.vn"))
            {
                slug = $"{slugBase}{suffix}";
                suffix++;
            }

            var user = new NguoiDung
            {
                MaSo = $"GV{nextNum:D3}",
                HoTen = Truncate(clean, 120),
                Email = Truncate($"{slug}@caodangvietmy.edu.vn", 150),
                VaiTro = "GiangVien",
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            user.MatKhauHash = DbSeeder.HashPassword(user, "123456");
            toAdd.Add(user);
            nextNum++;
        }

        if (toAdd.Count > 0)
        {
            _db.NguoiDungs.AddRange(toAdd);
            await _db.SaveChangesAsync(ct);
        }
    }

    private static string NormalizeLecturerKey(string name)
    {
        var s = Regex.Replace((name ?? string.Empty).Trim(), @"\s+", " ")
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();
        s = s.Replace("uỳ", "ùy").Replace("uý", "úy").Replace("uỷ", "ủy").Replace("uỹ", "ũy").Replace("uỵ", "ụy")
             .Replace("oà", "òa").Replace("oá", "óa").Replace("oả", "ỏa").Replace("oã", "õa").Replace("oạ", "ọa")
             .Replace("oè", "òe").Replace("oé", "óe").Replace("oẻ", "ỏe").Replace("oẽ", "õe").Replace("oẹ", "ọe");
        return s;
    }

    private static string ToEmailSlug(string name)
    {
        var s = name.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in s)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return Regex.Replace(sb.ToString(), @"[^a-zA-Z0-9]+", "").ToLowerInvariant();
    }

    private static bool ShouldIgnoreRoomKey(string roomKey)
    {
        if (string.IsNullOrEmpty(roomKey))
            return true;

        return roomKey is "tạidn" or "phòngtạidn" or "tạidoanhnghiệp" or "nghỉ" or "báonghỉ";
    }

    private static string CanonicalRoomKey(string raw)
    {
        var s = Regex.Replace((raw ?? string.Empty).Trim().Normalize(NormalizationForm.FormC), @"\s+", "").ToLowerInvariant();
        while (s.StartsWith("p."))
            s = s[2..];
        s = s.Replace("đl", "dl").Replace("–", "-");
        s = Regex.Replace(s, @"^(\d+)-?(dl|pd|cg)$", "$1-$2");
        return s switch
        {
            "máytính1" or "phòngmt1" or "mt1" => "máytính1",
            "máytính2" or "phòngmt2" or "mt2" => "máytính2",
            "phònghộitrường" => "hộitrường",
            _ => s
        };
    }

    private static string NormalizeCampus(string rawCampus, string rawRoom)
    {
        var combined = $"{rawCampus} {rawRoom}".ToLowerInvariant();
        if (combined.Contains("online") || combined.Contains("zoom") || combined.Contains("trực tuyến"))
            return "Online";
        if (combined.Contains("phúc") || combined.Contains("phuc") || combined.Contains("-pd") || combined.Contains(" pd"))
            return "Phúc diễn";
        if (combined.Contains("cầu giấy") || combined.Contains("cau giay") || combined.Contains("-cg") || combined.Contains(" cg"))
            return "Cầu Giấy";
        return "Dinhle";
    }

    private static string NormalizeBuoi(string? rawBuoi, TimeSpan start)
    {
        var b = (rawBuoi ?? string.Empty).Trim().ToLowerInvariant();
        if (b.Contains("sáng") || b.Contains("sang")) return "Sáng";
        if (b.Contains("chiều") || b.Contains("chieu")) return "Chiều";
        if (b.Contains("tối") || b.Contains("toi")) return "Tối";
        if (start.TotalHours < 12) return "Sáng";
        if (start.TotalHours < 17.5) return "Chiều";
        return "Tối";
    }

    private static bool TryParseTimeRange(string? rawGio, string? rawBuoi, out TimeSpan start, out TimeSpan end)
    {
        var s = (rawGio ?? string.Empty).Trim();
        var matches = Regex.Matches(s, @"(\d{1,2})\s*[:hH]\s*(\d{0,2})");
        if (matches.Count >= 2)
        {
            var h1 = int.Parse(matches[0].Groups[1].Value);
            var m1 = string.IsNullOrEmpty(matches[0].Groups[2].Value) ? 0 : int.Parse(matches[0].Groups[2].Value);
            var h2 = int.Parse(matches[1].Groups[1].Value);
            var m2 = string.IsNullOrEmpty(matches[1].Groups[2].Value) ? 0 : int.Parse(matches[1].Groups[2].Value);
            if (h1 is >= 0 and <= 23 && m1 is >= 0 and <= 59 && h2 is >= 0 and <= 23 && m2 is >= 0 and <= 59)
            {
                start = new TimeSpan(h1, m1, 0);
                end = new TimeSpan(h2, m2, 0);
                if (end > start) return true;
            }
        }

        var fallbackBuoi = (rawBuoi ?? string.Empty).Trim().ToLowerInvariant();
        if (fallbackBuoi.Contains("chiều") || fallbackBuoi.Contains("chieu"))
        {
            start = new TimeSpan(13, 0, 0);
            end = new TimeSpan(17, 0, 0);
            return true;
        }
        if (fallbackBuoi.Contains("tối") || fallbackBuoi.Contains("toi"))
        {
            start = new TimeSpan(18, 30, 0);
            end = new TimeSpan(21, 30, 0);
            return true;
        }
        if (fallbackBuoi.Contains("sáng") || fallbackBuoi.Contains("sang"))
        {
            start = new TimeSpan(7, 30, 0);
            end = new TimeSpan(11, 30, 0);
            return true;
        }

        start = default;
        end = default;
        return false;
    }

    private static string BuildRoomDisplayName(string maPhong, string coSo)
    {
        if (coSo == "Online") return "Phòng học trực tuyến";
        var campusLabel = coSo == "Dinhle" ? "Đinh lê" : coSo;
        return $"{maPhong} ({campusLabel})";
    }

    private static string DetectRoomType(string maPhong, string coSo)
    {
        var low = maPhong.ToLowerInvariant();
        if (coSo == "Online") return "Online";
        if (low.Contains("máy tính") || low.Contains("mt") || low.Contains("lab") || low.Contains("thực hành")) return "Thực hành";
        if (low.Contains("hội trường")) return "Hội trường";
        if (low.Contains("sân") || low.Contains("công viên")) return "Ngoài trời";
        return "Lý thuyết";
    }

    private static int DetectCapacity(string maPhong, string coSo)
    {
        var type = DetectRoomType(maPhong, coSo);
        return type switch
        {
            "Online" => 100,
            "Hội trường" => 120,
            "Ngoài trời" => 60,
            "Thực hành" => 35,
            _ => coSo == "Dinhle" ? 40 : 45
        };
    }

    private static string Truncate(string value, int maxLen)
        => value.Length <= maxLen ? value : value[..maxLen];

    private sealed class VietMyApiPayload
    {
        [JsonPropertyName("date")]
        public string? Date { get; set; }

        [JsonPropertyName("schedule")]
        public List<VietMyApiRow>? Schedule { get; set; }
    }

    private sealed class VietMyApiRow
    {
        [JsonPropertyName("coso")]
        public string? Coso { get; set; }

        [JsonPropertyName("buoi")]
        public string? Buoi { get; set; }

        [JsonPropertyName("gio")]
        public string? Gio { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [JsonPropertyName("phong")]
        public string? Phong { get; set; }

        [JsonPropertyName("lop")]
        public string? Lop { get; set; }

        [JsonPropertyName("mon")]
        public string? Mon { get; set; }

        [JsonPropertyName("gv")]
        public string? Gv { get; set; }
    }
}

