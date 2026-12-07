# Binus Marketplace (.NET 8) - IT Bootcamp 2026/2027

Arsitektur Separation of Concerns:

| Folder | Isi |
|---|---|
| `BinusMarketplace.Api/` | Backend ASP.NET Core Web API (Controller), EF Core + SQL Server, JWT, endpoint `/api/v1/...` |
| `BinusMarketplace.WebClient/` | Frontend ASP.NET Core Razor Pages + CSS/JS murni (tanpa Bootstrap). Tidak ada akses database; semua data lewat HTTP ke API |
| `Database/BinusMarketplace.sql` | DDL (CREATE TABLE) + DML (seed data) |
| `Docs/ERD.png`, `ERD.pdf`, `ERD.md` | Dokumen ERD |

## Cara menjalankan
1. Install .NET 8 SDK dan SQL Server (atau LocalDB).
2. Jalankan `Database/BinusMarketplace.sql` di SSMS / Azure Data Studio (membuat DB `BinusMarketplace`, tabel, dan data contoh).
3. Cek connection string di `BinusMarketplace.Api/appsettings.json`
   (LocalDB: `Server=(localdb)\\MSSQLLocalDB;Database=BinusMarketplace;Trusted_Connection=True;TrustServerCertificate=True;`).
4. Jalankan dua project (dua terminal):
   ```
   dotnet run --project BinusMarketplace.Api          # http://localhost:5100
   dotnet run --project BinusMarketplace.WebClient    # http://localhost:5200
   ```
5. Buka http://localhost:5200 . Akun seed (password semua: `Password123`):
   `steven_alokie25`, `alex_b`, `jane_s`, `john_doe`.

Jika port API diubah, sesuaikan `Api:BaseUrl` di `WebClient/appsettings.json` dan `Cors:AllowedOrigins` di `Api/appsettings.json`.

## Ringkasan endpoint (semua `/api/v1`)
| Method | Path | Keterangan |
|---|---|---|
| POST | /auth/register, /auth/login | Login gagal 5x -> 429 selama 5 menit |
| GET | /products?scope=mine\|market&search=&page=&pageSize= | Maks 30 data teratas, 8 per halaman |
| GET/PUT/DELETE | /products/{id} | PUT & DELETE hanya pemilik |
| POST | /products | multipart: name, price, description, images (1-10, jpg/jpeg/png) |
| POST | /products/{id}/sold | Mark as Sold |
| GET/POST | /products/{id}/comments | POST membuat notifikasi untuk penjual |
| GET, POST | /notifications, /notifications/read | |
| GET/PUT | /profile ; PUT /profile/password | |

## Checklist testing manual
- Login: benar, salah (popup "Username atau password salah"), kosong (inline), 5x salah (429).
- Register: kosong, password beda, telepon non-angka, BOD masa depan / < 13 tahun, username duplikat.
- Create listing: 0 foto, 11 foto, file .gif, harga 0 / negatif / huruf, simpan sukses.
- Edit: hapus semua foto (ditolak), harga "2.500", deskripsi > 2000, simpan sukses (toast).
- Detail: klik thumbnail, komentar kosong/spasi, komentar > 500, Mark as Sold, Delete.
- Login sebagai user lain, komentar di produk Steven -> lonceng Steven bertambah.
- Profile: foto > 2MB / non JPG-PNG, simpan profil tanpa mengisi sandi, ganti sandi.
- Logout lalu buka `/` langsung (harus kembali ke login).
