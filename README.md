# PetHeal Veteriner Kliniği

GitHub: https://github.com/burakcanozdag/webprogramlama

Öğrenci numarası: B241210097
Ad soyad: Burak Can Özdağ
Ders grubu: 1-B

Web Programlama dersi proje ödevi. Veteriner kliniği için randevu ve hasta takip sistemi geliştirilecektir.

## Veritabanı

Kayıtlar SQLite dosyasında durur. Tablolar Entity Framework Core Code First ile oluşturulur.

```mermaid
erDiagram
    Klinik ||--o{ KlinikCalismaSaati : saat
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ VeterinerHekim : calistirir
    VeterinerHekim ||--o{ VeterinerUzmanlik : uzmanlik
    VeterinerHekim ||--o{ VeterinerMusaitlik : musaitlik
    VeterinerHekim ||--o{ VeterinerHizmet : verir
    Hizmet ||--o{ VeterinerHizmet : secilir
    UygulamaKullanicisi ||--o| VeterinerHekim : giris
    UygulamaKullanicisi ||--o{ EvcilHayvan : sahip
    EvcilHayvan ||--o{ AsiKaydi : asi
    EvcilHayvan ||--o{ Randevu : randevu
    Hizmet ||--o{ Randevu : hizmet
    VeterinerHekim ||--o{ Randevu : hekim
```

Kimlik tabloları `AspNetUsers` ve `AspNetRoles` içindedir. Roller Admin, Veteriner ve Uye'dir.

## Hesaplar

Üç rol vardır: Admin, Veteriner ve Üye. Kayıt olan kişi üye olur. Admin hesabı uygulama açılınca hazır gelir: b241210097@sakarya.edu.tr / sau.

## Klinik ve hizmetler

Admin klinik adını, adresini ve çalışma saatlerini düzenler. Hizmetler süre ve ücretle eklenir, güncellenir ve silinir.

## Hekimler

Admin hekim ekler. Her hekimin giriş hesabı, uzmanlık alanı, verebildiği hizmetleri ve haftalık müsaitliği vardır. Randevu yalnız bu saatlere alınacaktır.

## Evcil hayvan ve aşı

Üye birden fazla evcil hayvan kaydeder. Tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf tutulur. Her hayvanın aşı adı, yapıldığı tarih ve sonraki doz tarihi vardır. Üye başka bir üyenin hayvanını göremez.

## Randevu

Üye hayvanını, hizmeti ve tarihi seçer. Sistem hekimin müsaitliğini ve hizmet süresini hesaba katarak boş saatleri gösterir. Dolu saate randevu alınamaz. Yeni randevu Bekliyor durumunda oluşur. İlgili hekim veya admin randevuyu onaylar ya da reddeder. Onaylanan randevuya muayene notu yazılınca durum Tamamlandı olur. Üye, adres çubuğundaki numarayı değiştirerek başkasının randevusunu göremez.

## REST API

Cevaplar tablo nesnesi değil, DTO'dur.

- `GET /api/veterinerler` tüm hekimleri listeler. Hekimler sayfası bu adresi jQuery ile çağırır.
- `GET /api/randevular/uygun-hekimler?hizmetId=1&tarih=2026-12-20` seçilen gün ve hizmet için boş hekimleri döner.
- `GET /api/evcil-hayvanlar/{id}/asilar` aşı geçmişini ve yaklaşan aşıları döner. Başkasının hayvanında 404 gelir.
- `GET /api/raporlar/hizmet-ciro` admin içindir. LINQ ile hizmete göre randevu sayısı ve ciroyu gruplar.
- `POST /api/randevular` üye için Bekliyor durumunda randevu açar. Başarılı cevap 201, çakışma 400 döner.

Hatalı tarih isteği:

`GET /api/randevular/uygun-hekimler?hizmetId=1&tarih=15.12.2026`

Durum kodu 400. Cevap:

```json
{ "mesaj": "tarih yyyy-MM-dd biçiminde olmalı." }
```

Dolu saate oluşturma isteği:

```json
{ "hayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-16T09:00:00" }
```

Çakışırsa durum kodu 400. Cevap:

```json
{ "mesaj": "Bu saat, hizmet süresi kadar yer kaplayan başka bir randevu ile çakışıyor." }
```

## MCP

Uç: `http://localhost:5293/mcp`

Anahtarsız istek kabul edilmez. Giriş yaptıktan sonra MCP anahtarı sayfasından anahtar üretilir. Araçlar sayfa ve REST API ile aynı randevu servisini kullanır ve yalnız anahtarın sahibinin verisini döner.

- `hizmetleri_listele`
- `uygun_saatler`
- `asi_takvimi`
- `randevu_olustur` (Bekliyor durumunda randevu yazar)

## Ekran görüntüleri

Ana sayfa:

![PetHeal ana sayfa](ana-sayfa.png)

Randevu alma:

![Randevu alma](randevu.png)

Ciro raporu:

![Ciro raporu](ciro.png)

MCP Inspector'da Boncuk'un aşı takvimi:

![MCP aşı takvimi](mcp.png)