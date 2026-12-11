# PatiPark Veteriner Kliniği

Öğrenci numarası: B241210097
Ad soyad: Burak Can Özdağ
Ders grubu: 1-B

Web Programlama dersi proje ödevi. Veteriner kliniği için randevu ve hasta takip sistemi geliştirilecektir.

## Veritabanı

Kayıtlar SQLite dosyasında durur. Tablolar Entity Framework Core Code First ile oluşturulur. Klinik, hizmet, hekim, evcil hayvan, aşı ve randevu tabloları bu adımda eklendi.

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