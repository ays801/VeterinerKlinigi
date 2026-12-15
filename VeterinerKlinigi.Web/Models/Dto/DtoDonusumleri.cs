using VeterinerKlinigi.Web.Helpers;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Models.Dto;

// Entity -> DTO dönüşümleri tek yerde
public static class DtoDonusumleri
{
    public static HizmetDto ToDto(this Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);

    public static VeterinerDto ToDto(this Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.UzmanlikAlani.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        v.Hizmetler.OrderBy(h => h.Ad).Select(h => new HizmetOzetDto(h.Id, h.Ad)).ToList(),
        v.MusaitlikSaatleri
            .OrderBy(m => GunYardimci.Sira(m.Gun)).ThenBy(m => m.BaslangicSaati)
            .Select(m => new CalismaSaatiDto(GunYardimci.Ad(m.Gun), m.BaslangicSaati.ToString("HH:mm"), m.BitisSaati.ToString("HH:mm")))
            .ToList());

    public static AsiDto ToDto(this AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, HayvanYardimci.AsiDurumu(a.SonrakiDozTarihi).Metin);

    public static AsiTakvimiDto ToDto(this AsiTakvimi t) => new(
        t.Hayvan.Id,
        t.Hayvan.Ad,
        t.Hayvan.Tur,
        t.Gecmis.Select(a => a.ToDto()).ToList(),
        t.Yaklasan.Select(a => a.ToDto()).ToList());

    // Hizmet / Veteriner / EvcilHayvan Include ile yüklenmiş olmalı
    public static RandevuDto ToDto(this Randevu r) => new(
        r.Id,
        r.BaslangicZamani,
        r.BitisZamani,
        r.Durum.ToString(),
        r.EvcilHayvanId,
        r.EvcilHayvan.Ad,
        r.HizmetId,
        r.Hizmet.Ad,
        r.VeterinerId,
        r.Veteriner.AdSoyad,
        r.SureDakika,
        r.Ucret,
        r.MuayeneNotu);
}
