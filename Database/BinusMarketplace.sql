/* =====================================================================
   Binus Marketplace - Database Script (SQL Server)
   Berisi: DDL (CREATE TABLE) + DML (seed data) agar aplikasi langsung bisa diuji.
   Script ini aman dijalankan ulang (tabel lama di-drop terlebih dahulu).

   Akun seed (semua password: Password123)
     steven_alokie25 | alex_b | jane_s | john_doe
   ===================================================================== */
IF DB_ID(N'BinusMarketplace') IS NULL
    CREATE DATABASE BinusMarketplace;
GO
USE BinusMarketplace;
GO

/* ---------- DROP (urutan dari tabel anak ke induk) ---------- */
IF OBJECT_ID(N'dbo.Notifications',  N'U') IS NOT NULL DROP TABLE dbo.Notifications;
IF OBJECT_ID(N'dbo.Comments',       N'U') IS NOT NULL DROP TABLE dbo.Comments;
IF OBJECT_ID(N'dbo.ProductImages',  N'U') IS NOT NULL DROP TABLE dbo.ProductImages;
IF OBJECT_ID(N'dbo.Products',       N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Users',          N'U') IS NOT NULL DROP TABLE dbo.Users;
GO

/* ---------- DDL ---------- */
CREATE TABLE dbo.Users (
    Id               INT IDENTITY(1,1) NOT NULL,
    Username         NVARCHAR(50)  NOT NULL,
    PasswordHash     NVARCHAR(255) NOT NULL,
    FirstName        NVARCHAR(100) NOT NULL,
    LastName         NVARCHAR(100) NOT NULL CONSTRAINT DF_Users_LastName DEFAULT N'',
    BirthDate        DATE          NOT NULL,
    Gender           NVARCHAR(10)  NOT NULL,
    PhoneNumber      NVARCHAR(20)  NOT NULL,
    Address          NVARCHAR(500) NOT NULL,
    AvatarPath       NVARCHAR(300) NULL,
    CreatedAt        DATETIME2     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    LastActiveAt     DATETIME2     NOT NULL CONSTRAINT DF_Users_LastActiveAt DEFAULT SYSUTCDATETIME(),
    FailedLoginCount INT           NOT NULL CONSTRAINT DF_Users_Failed DEFAULT 0,
    LockoutUntil     DATETIME2     NULL,
    CONSTRAINT PK_Users PRIMARY KEY (Id),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT CK_Users_Gender CHECK (Gender IN (N'Male', N'Female'))
);

CREATE TABLE dbo.Products (
    Id          INT IDENTITY(1,1) NOT NULL,
    SellerId    INT            NOT NULL,
    Name        NVARCHAR(150)  NOT NULL,
    Price       DECIMAL(18,2)  NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    IsSold      BIT            NOT NULL CONSTRAINT DF_Products_IsSold DEFAULT 0,
    CreatedAt   DATETIME2      NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2      NOT NULL CONSTRAINT DF_Products_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Products PRIMARY KEY (Id),
    CONSTRAINT FK_Products_Users_SellerId FOREIGN KEY (SellerId) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_Products_Price CHECK (Price > 0)
);
CREATE INDEX IX_Products_SellerId_IsSold ON dbo.Products (SellerId, IsSold);
CREATE INDEX IX_Products_CreatedAt ON dbo.Products (CreatedAt DESC);

CREATE TABLE dbo.ProductImages (
    Id        INT IDENTITY(1,1) NOT NULL,
    ProductId INT           NOT NULL,
    ImagePath NVARCHAR(300) NOT NULL,
    SortOrder INT           NOT NULL CONSTRAINT DF_ProductImages_SortOrder DEFAULT 0,
    CONSTRAINT PK_ProductImages PRIMARY KEY (Id),
    CONSTRAINT FK_ProductImages_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
CREATE INDEX IX_ProductImages_ProductId ON dbo.ProductImages (ProductId);

CREATE TABLE dbo.Comments (
    Id        INT IDENTITY(1,1) NOT NULL,
    ProductId INT           NOT NULL,
    UserId    INT           NOT NULL,
    Content   NVARCHAR(500) NOT NULL,
    CreatedAt DATETIME2     NOT NULL CONSTRAINT DF_Comments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Comments PRIMARY KEY (Id),
    CONSTRAINT FK_Comments_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Comments_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
CREATE INDEX IX_Comments_ProductId ON dbo.Comments (ProductId, CreatedAt);

CREATE TABLE dbo.Notifications (
    Id          INT IDENTITY(1,1) NOT NULL,
    RecipientId INT           NOT NULL,   -- penjual yang menerima notifikasi
    SenderId    INT           NOT NULL,   -- calon pembeli yang mengirim komentar
    ProductId   INT           NOT NULL,
    Message     NVARCHAR(500) NOT NULL,
    IsRead      BIT           NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT 0,
    CreatedAt   DATETIME2     NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Notifications PRIMARY KEY (Id),
    CONSTRAINT FK_Notifications_Recipient FOREIGN KEY (RecipientId) REFERENCES dbo.Users(Id),
    CONSTRAINT FK_Notifications_Sender    FOREIGN KEY (SenderId)    REFERENCES dbo.Users(Id),
    CONSTRAINT FK_Notifications_Products  FOREIGN KEY (ProductId)   REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
CREATE INDEX IX_Notifications_Recipient ON dbo.Notifications (RecipientId, CreatedAt DESC);
GO

/* ---------- DML / SEED ---------- */
SET NOCOUNT ON;

-- Users (password semua akun: Password123)
INSERT INTO dbo.Users (Username, PasswordHash, FirstName, LastName, BirthDate, Gender, PhoneNumber, Address, LastActiveAt) VALUES
  (N'steven_alokie25', N'v1.100000.EkqhXwCDuitRwELP3mRdGQ==.RzrJ1MizAXG6cRgT8ar+4313rm9Oe0w9MdkXrzlAMts=', N'Steven', N'', '2001-05-14', N'Male', N'081234567890', N'Jl. Daan mogot Blok G No. 77', SYSUTCDATETIME()),
  (N'alex_b', N'v1.100000.4kGiDer4ohIS2V80JGQX9A==.kfiCxct+Mi9YoqwmO/tAgdTsFFZf5r57yv8eWJBj58U=', N'Alex', N'B', '2000-08-21', N'Male', N'081298765432', N'Jl. Kebon Jeruk Raya No. 12, Jakarta Barat', DATEADD(HOUR,-1,SYSUTCDATETIME())),
  (N'jane_s', N'v1.100000.LdyqrEwcTaN3RK5m6yvncw==.9JVCjqEG/YFjxjG5CjyG9wtY/qDtQ8LF08+2Kn03aSY=', N'Jane', N'S', '2001-11-02', N'Female', N'085711223344', N'Jl. Syahdan No. 9, Jakarta Barat', DATEADD(HOUR,-5,SYSUTCDATETIME())),
  (N'john_doe', N'v1.100000.xEVjDBoLbj0PwErfmy1ZhQ==.MauTBgZMBHn/y4QEiLoY+35GPYfgbKvQyyTe597mzys=', N'John', N'Doe', '1999-03-30', N'Male', N'082122334455', N'Jl. Anggrek Neli Murni No. 5, Jakarta Barat', DATEADD(HOUR,-2,SYSUTCDATETIME()));

-- Products
INSERT INTO dbo.Products (SellerId, Name, Price, Description, IsSold, CreatedAt, UpdatedAt) VALUES
  (1, N'Raket Padel Hirostar Alien Pro', 2500000.00, N'Raket padel Hirostar Alien Pro (Tolito Aguirre Signature) dirancang khusus untuk pemain agresif yang ingin mendominasi area net. Profil raket ini menawarkan keseimbangan yang solid, memberikan transisi sempurna bagi pemain yang ingin beralih dari raket hybrid yang lebih ringan ke opsi high-power tanpa mengorbankan stabilitas pukulan.

Spesifikasi & Kondisi Barang:
- Tipe Permainan: Power & Attack (Cocok untuk volleyball agresif dan smash keras).
- Fitur Khusus: Dilengkapi teknologi Anti-Vibration Core untuk meredam getaran maksimal saat benturan berintensitas tinggi.
- Kondisi: Bekas pakai (pre-loved), material face dan frame masih sangat solid dan terawat sesuai tampilan pada foto asli.
- Kelengkapan: Dilengkapi grip hitam bawaan yang masih tebal dan nyaman.
- Harga: IDR 2.500.000. Silakan manfaatkan kolom komentar di bawah untuk berdiskusi atau melakukan penawaran harga.', 0, DATEADD(HOUR,-1,SYSUTCDATETIME()), DATEADD(HOUR,-1,SYSUTCDATETIME())),
  (1, N'Raket Padel Metalbone CTRL 3.4 2025', 3500000.00, N'Raket padel Metalbone CTRL 3.4 edisi 2025. Fokus pada kontrol dan presisi, cocok untuk pemain intermediate hingga advance. Kondisi mulus, baru dipakai beberapa kali. Dilengkapi tas dan grip original.', 0, DATEADD(HOUR,-2,SYSUTCDATETIME()), DATEADD(HOUR,-2,SYSUTCDATETIME())),
  (1, N'Bola Padel Head Pro (3 pcs)', 150000.00, N'Bola padel Head Pro isi 3 pcs, masih bertekanan bagus. Sudah terjual.', 1, DATEADD(HOUR,-30,SYSUTCDATETIME()), DATEADD(HOUR,-30,SYSUTCDATETIME())),
  (4, N'Crocs Classic Clog', 300000.00, N'Set sail with this stunning One Piece "Thousand Sunny" edition of the Crocs Classic Clog, a must-have piece for true fans and collectors. This pair is in absolutely pristine condition and has never been worn. It was purchased strictly as a collector''s item and kept purely for display purposes on a shelf. Featuring intricate Thousand Sunny ship elements—including the iconic lion figurehead, Jolly Roger sails, and wood-plank deck styling—this is a flawless piece of memorabilia perfect for anyone looking to showcase their love for the series rather than just everyday footwear.', 0, DATEADD(HOUR,-3,SYSUTCDATETIME()), DATEADD(HOUR,-3,SYSUTCDATETIME())),
  (2, N'iPhone 15 1TB', 18000000.00, N'iPhone 15 kapasitas 1TB, kondisi mulus 99%, battery health 100%. Fullset box dan kabel original. Garansi iBox masih panjang.', 0, DATEADD(HOUR,-4,SYSUTCDATETIME()), DATEADD(HOUR,-4,SYSUTCDATETIME())),
  (2, N'Yamaha R6 2012', 100000000.00, N'Yamaha R6 tahun 2012, pajak hidup, surat lengkap, mesin halus, kilometer rendah. Siap pakai, tinggal gas. Bisa COD di area Jakarta.', 0, DATEADD(HOUR,-5,SYSUTCDATETIME()), DATEADD(HOUR,-5,SYSUTCDATETIME())),
  (3, N'Sepatu tennis Lotto', 1500000.00, N'Sepatu tennis Lotto ukuran 43, kondisi bagus, sol masih tebal. Cocok untuk lapangan hard court maupun clay.', 0, DATEADD(HOUR,-6,SYSUTCDATETIME()), DATEADD(HOUR,-6,SYSUTCDATETIME())),
  (2, N'Mechanical Keyboard Keychron K2', 1200000.00, N'Mechanical Keyboard Keychron K2 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-7,SYSUTCDATETIME()), DATEADD(HOUR,-7,SYSUTCDATETIME())),
  (3, N'Sepeda Lipat Pacific Noris', 2750000.00, N'Sepeda Lipat Pacific Noris dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-8,SYSUTCDATETIME()), DATEADD(HOUR,-8,SYSUTCDATETIME())),
  (4, N'Kamera Fujifilm X-T30', 9500000.00, N'Kamera Fujifilm X-T30 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-9,SYSUTCDATETIME()), DATEADD(HOUR,-9,SYSUTCDATETIME())),
  (2, N'Headphone Sony WH-1000XM4', 3200000.00, N'Headphone Sony WH-1000XM4 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-10,SYSUTCDATETIME()), DATEADD(HOUR,-10,SYSUTCDATETIME())),
  (3, N'Meja Belajar Lipat Kayu', 450000.00, N'Meja Belajar Lipat Kayu dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-11,SYSUTCDATETIME()), DATEADD(HOUR,-11,SYSUTCDATETIME())),
  (4, N'Jaket Denim Levi''s Trucker', 650000.00, N'Jaket Denim Levi''s Trucker dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-12,SYSUTCDATETIME()), DATEADD(HOUR,-12,SYSUTCDATETIME())),
  (2, N'Buku Clean Code (Bahasa Indonesia)', 120000.00, N'Buku Clean Code (Bahasa Indonesia) dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-13,SYSUTCDATETIME()), DATEADD(HOUR,-13,SYSUTCDATETIME())),
  (3, N'PlayStation 5 Slim Disc Edition', 7500000.00, N'PlayStation 5 Slim Disc Edition dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-14,SYSUTCDATETIME()), DATEADD(HOUR,-14,SYSUTCDATETIME())),
  (4, N'Tas Ransel Eiger 40L', 550000.00, N'Tas Ransel Eiger 40L dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-15,SYSUTCDATETIME()), DATEADD(HOUR,-15,SYSUTCDATETIME())),
  (2, N'Monitor LG UltraGear 27 inch', 2900000.00, N'Monitor LG UltraGear 27 inch dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-16,SYSUTCDATETIME()), DATEADD(HOUR,-16,SYSUTCDATETIME())),
  (3, N'Gitar Akustik Yamaha F310', 1100000.00, N'Gitar Akustik Yamaha F310 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-17,SYSUTCDATETIME()), DATEADD(HOUR,-17,SYSUTCDATETIME())),
  (4, N'Rice Cooker Philips 1.8L', 400000.00, N'Rice Cooker Philips 1.8L dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-18,SYSUTCDATETIME()), DATEADD(HOUR,-18,SYSUTCDATETIME())),
  (2, N'Sepatu Lari Nike Pegasus 40', 1350000.00, N'Sepatu Lari Nike Pegasus 40 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-19,SYSUTCDATETIME()), DATEADD(HOUR,-19,SYSUTCDATETIME())),
  (3, N'Kipas Angin Berdiri Miyako', 275000.00, N'Kipas Angin Berdiri Miyako dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-20,SYSUTCDATETIME()), DATEADD(HOUR,-20,SYSUTCDATETIME())),
  (4, N'Lampu Belajar LED Xiaomi', 180000.00, N'Lampu Belajar LED Xiaomi dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-21,SYSUTCDATETIME()), DATEADD(HOUR,-21,SYSUTCDATETIME())),
  (2, N'Mouse Logitech MX Master 3S', 1250000.00, N'Mouse Logitech MX Master 3S dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-22,SYSUTCDATETIME()), DATEADD(HOUR,-22,SYSUTCDATETIME())),
  (3, N'Smartwatch Garmin Forerunner 55', 2300000.00, N'Smartwatch Garmin Forerunner 55 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-23,SYSUTCDATETIME()), DATEADD(HOUR,-23,SYSUTCDATETIME())),
  (4, N'Raket Badminton Yonex Astrox 77', 1450000.00, N'Raket Badminton Yonex Astrox 77 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-24,SYSUTCDATETIME()), DATEADD(HOUR,-24,SYSUTCDATETIME())),
  (2, N'Skateboard Complete 8.0 inch', 600000.00, N'Skateboard Complete 8.0 inch dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-25,SYSUTCDATETIME()), DATEADD(HOUR,-25,SYSUTCDATETIME())),
  (3, N'Tenda Camping Eiger 4 Orang', 1750000.00, N'Tenda Camping Eiger 4 Orang dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-26,SYSUTCDATETIME()), DATEADD(HOUR,-26,SYSUTCDATETIME())),
  (4, N'Speaker JBL Flip 6', 1650000.00, N'Speaker JBL Flip 6 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-27,SYSUTCDATETIME()), DATEADD(HOUR,-27,SYSUTCDATETIME())),
  (2, N'Koleksi Novel Harry Potter 1-7', 850000.00, N'Koleksi Novel Harry Potter 1-7 dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-28,SYSUTCDATETIME()), DATEADD(HOUR,-28,SYSUTCDATETIME())),
  (3, N'Kursi Gaming Ergonomis', 1900000.00, N'Kursi Gaming Ergonomis dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-29,SYSUTCDATETIME()), DATEADD(HOUR,-29,SYSUTCDATETIME())),
  (4, N'Iron Man Funko Pop Original', 250000.00, N'Iron Man Funko Pop Original dalam kondisi baik dan terawat. Pemakaian wajar, fungsi normal 100%. Silakan tanyakan lewat kolom komentar untuk detail dan negosiasi harga.', 0, DATEADD(HOUR,-30,SYSUTCDATETIME()), DATEADD(HOUR,-30,SYSUTCDATETIME()));

-- ProductImages (file gambar ada di BinusMarketplace.Api/wwwroot/uploads/seed)
INSERT INTO dbo.ProductImages (ProductId, ImagePath, SortOrder) VALUES
  (1, N'/uploads/seed/p1_1.png', 0),
  (1, N'/uploads/seed/p1_2.png', 1),
  (2, N'/uploads/seed/p2_1.png', 0),
  (3, N'/uploads/seed/p3_1.png', 0),
  (4, N'/uploads/seed/p4_1.png', 0),
  (4, N'/uploads/seed/p4_2.png', 1),
  (5, N'/uploads/seed/p5_1.png', 0),
  (6, N'/uploads/seed/p6_1.png', 0),
  (7, N'/uploads/seed/p7_1.png', 0),
  (8, N'/uploads/seed/p8_1.png', 0),
  (9, N'/uploads/seed/p9_1.png', 0),
  (10, N'/uploads/seed/p10_1.png', 0),
  (11, N'/uploads/seed/p11_1.png', 0),
  (12, N'/uploads/seed/p12_1.png', 0),
  (13, N'/uploads/seed/p13_1.png', 0),
  (14, N'/uploads/seed/p14_1.png', 0),
  (15, N'/uploads/seed/p15_1.png', 0),
  (16, N'/uploads/seed/p16_1.png', 0),
  (17, N'/uploads/seed/p17_1.png', 0),
  (18, N'/uploads/seed/p18_1.png', 0),
  (19, N'/uploads/seed/p19_1.png', 0),
  (20, N'/uploads/seed/p20_1.png', 0),
  (21, N'/uploads/seed/p21_1.png', 0),
  (22, N'/uploads/seed/p22_1.png', 0),
  (23, N'/uploads/seed/p23_1.png', 0),
  (24, N'/uploads/seed/p24_1.png', 0),
  (25, N'/uploads/seed/p25_1.png', 0),
  (26, N'/uploads/seed/p26_1.png', 0),
  (27, N'/uploads/seed/p27_1.png', 0),
  (28, N'/uploads/seed/p28_1.png', 0),
  (29, N'/uploads/seed/p29_1.png', 0),
  (30, N'/uploads/seed/p30_1.png', 0),
  (31, N'/uploads/seed/p31_1.png', 0);

-- Comments
-- Produk 1 = Raket Hirostar (Steven), Produk 4 = Crocs (John Doe)
INSERT INTO dbo.Comments (ProductId, UserId, Content, CreatedAt) VALUES
  (1, 2, N'Can the price be negotiated to 2000k? I want to buy the racket.', DATEADD(MINUTE,-2,SYSUTCDATETIME())),
  (1, 3, N'Halo, apakah barang ini masih ada? Saya butuh secepatnya. Tolong kabari ya, terima kasih banyak!', DATEADD(HOUR,-1,SYSUTCDATETIME())),
  (4, 1, N'Is this still available?', DATEADD(HOUR,-2,SYSUTCDATETIME())),
  (4, 4, N'Yes, it is! Let me know if you want to COD at campus.', DATEADD(MINUTE,-90,SYSUTCDATETIME()));

-- Notifications (komentar pembeli -> penjual)
INSERT INTO dbo.Notifications (RecipientId, SenderId, ProductId, Message, IsRead, CreatedAt) VALUES
  (1, 2, 1, N'Can the price be negotiated to 2000k? I want to buy the racket.', 0, DATEADD(MINUTE,-2,SYSUTCDATETIME())),
  (1, 3, 1, N'Halo, apakah barang ini masih ada? Saya butuh secepatnya. Tolong kabari ya, terima kasih banyak!', 0, DATEADD(HOUR,-1,SYSUTCDATETIME())),
  (4, 1, 4, N'Is this still available?', 1, DATEADD(HOUR,-2,SYSUTCDATETIME()));
GO

SELECT (SELECT COUNT(*) FROM dbo.Users)         AS Users,
       (SELECT COUNT(*) FROM dbo.Products)      AS Products,
       (SELECT COUNT(*) FROM dbo.ProductImages) AS ProductImages,
       (SELECT COUNT(*) FROM dbo.Comments)      AS Comments,
       (SELECT COUNT(*) FROM dbo.Notifications) AS Notifications;
GO
