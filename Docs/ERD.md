# ERD - Binus Marketplace

Gambar: `ERD.png` / `ERD.pdf` (folder yang sama). Versi teks (Mermaid) di bawah ini.

```mermaid
erDiagram
    Users ||--o{ Products : "menjual (SellerId)"
    Products ||--|{ ProductImages : "memiliki foto (1..10)"
    Products ||--o{ Comments : "dikomentari"
    Users ||--o{ Comments : "menulis (UserId)"
    Users ||--o{ Notifications : "menerima (RecipientId)"
    Users ||--o{ Notifications : "mengirim (SenderId)"
    Products ||--o{ Notifications : "memicu (ProductId)"

    Users {
        int Id PK
        nvarchar Username UK
        nvarchar PasswordHash
        nvarchar FirstName
        nvarchar LastName
        date BirthDate
        nvarchar Gender
        nvarchar PhoneNumber
        nvarchar Address
        nvarchar AvatarPath
        datetime2 CreatedAt
        datetime2 LastActiveAt
        int FailedLoginCount
        datetime2 LockoutUntil
    }
    Products {
        int Id PK
        int SellerId FK
        nvarchar Name
        decimal Price
        nvarchar Description
        bit IsSold
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ProductImages {
        int Id PK
        int ProductId FK
        nvarchar ImagePath
        int SortOrder
    }
    Comments {
        int Id PK
        int ProductId FK
        int UserId FK
        nvarchar Content
        datetime2 CreatedAt
    }
    Notifications {
        int Id PK
        int RecipientId FK
        int SenderId FK
        int ProductId FK
        nvarchar Message
        bit IsRead
        datetime2 CreatedAt
    }
```

## Penjelasan singkat

| Tabel | Fungsi | Catatan |
|---|---|---|
| Users | Akun, profil, keamanan login | `Username` unik. `FailedLoginCount`/`LockoutUntil` untuk pencegahan bruteforce (HTTP 429). `LastActiveAt` dipakai untuk "Active 2 hours ago" pada Seller Info. |
| Products | Barang jualan | `IsSold = 1` -> hilang dari marketplace pembeli, tetap tampil "SOLD" di My Listings. |
| ProductImages | Foto produk (min 1, maks 10) | Path file di `wwwroot/uploads`. `ON DELETE CASCADE` dari Products. |
| Comments | Komentar/tanya-jawab pada produk | Maks 500 karakter. `ON DELETE CASCADE` dari Products. |
| Notifications | Notifikasi untuk penjual saat ada komentar dari calon pembeli | Dibuat otomatis oleh Backend API saat komentar berhasil disimpan. |

Relasi ke `Users` memakai `NO ACTION` (menghindari multiple cascade path di SQL Server).
