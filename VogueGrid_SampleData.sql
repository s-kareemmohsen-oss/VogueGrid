USE VogueGrid;
GO

SET NOCOUNT ON;
GO

-- Clear existing rows in foreign-key-safe order
DELETE FROM Review;
DELETE FROM Return_Exchange;
DELETE FROM Order_Item;
DELETE FROM Customer_Order;
DELETE FROM Payment;
DELETE FROM Stocks;
DELETE FROM Product_Variant;
DELETE FROM Clothing_Item;
DELETE FROM Customer;
DELETE FROM Sales_Associate;
DELETE FROM Administrator;
DELETE FROM Account;
DELETE FROM Store_Branch;
GO

-- 1. Store_Branch (10 rows)
INSERT INTO Store_Branch (Branch_ID, Branch_Name, City, Street, Building_No) VALUES
  (1, 'Cairo Downtown Flagship', 'Cairo', 'Talaat Harb St', '14B'),
  (2, 'Mall of Arabia Store', 'Giza', 'Juhayna Square', 'Unit 204'),
  (3, 'San Stefano Galleria', 'Alexandria', 'El Geish Rd', '399'),
  (4, 'Citystars Nasr City', 'Cairo', 'Omar Ibn El-Khattab St', 'Phase 2-L3'),
  (5, 'Point 90 New Cairo', 'New Cairo', '90th Street South', 'Bldg 90'),
  (6, 'Mall of Egypt Store', 'Giza', 'Al Wahat Rd', 'Gate E-12'),
  (7, 'Maadi Grand Mall', 'Cairo', 'Road 250', '18'),
  (8, 'Heliopolis Korba Boutique', 'Cairo', 'Baghdad St', '27'),
  (9, 'Mansoura Nile Plaza', 'Mansoura', 'El Gomhouria St', '52'),
  (10, 'Tanta Delta Center', 'Tanta', 'El Bahr St', '88');
GO

-- 2. Account (36 rows)
INSERT INTO Account (Account_ID, Username, Email, Password_Hash, Phone_Number, First_Name, Last_Name) VALUES
  (1, 'a_ahmed', 'a-ahmed@voguegrid.com', 'HASH_ADMIN_101', '+201001000001', 'Ahmed', 'Khaled'),
  (2, 'a_kareem', 'a-kareem@voguegrid.com', 'HASH_ADMIN_102', '+201001000002', 'Kareem', 'Hassan'),
  (3, 'a_marwan', 'a-marwan@voguegrid.com', 'HASH_ADMIN_103', '+201001000003', 'Marwan', 'Tarek'),
  (4, 'a_eyad', 'a-eyad@voguegrid.com', 'HASH_ADMIN_104', '+201001000004', 'Eyad', 'Mostafa'),
  (5, 's_omar', 's-omar@voguegrid.com', 'HASH_ASSOC_201', '+201112000005', 'Omar', 'Samy'),
  (6, 's_nadia', 's-nadia@voguegrid.com', 'HASH_ASSOC_202', '+201112000006', 'Nadia', 'Fawzy'),
  (7, 's_yasser', 's-yasser@voguegrid.com', 'HASH_ASSOC_203', '+201112000007', 'Yasser', 'Gamal'),
  (8, 's_salma', 's-salma@voguegrid.com', 'HASH_ASSOC_204', '+201112000008', 'Salma', 'Adel'),
  (9, 's_hany', 's-hany@voguegrid.com', 'HASH_ASSOC_205', '+201112000009', 'Hany', 'Nabil'),
  (10, 's_dina', 's-dina@voguegrid.com', 'HASH_ASSOC_206', '+201112000010', 'Dina', 'Wael'),
  (11, 's_sherif', 's-sherif@voguegrid.com', 'HASH_ASSOC_207', '+201112000011', 'Sherif', 'Magdy'),
  (12, 's_mona', 's-mona@voguegrid.com', 'HASH_ASSOC_208', '+201112000012', 'Mona', 'Refaat'),
  (13, 's_ramy', 's-ramy@voguegrid.com', 'HASH_ASSOC_209', '+201112000013', 'Ramy', 'Ashraf'),
  (14, 's_farida', 's-farida@voguegrid.com', 'HASH_ASSOC_210', '+201112000014', 'Farida', 'Lotfy'),
  (15, 'c_youssef', 'c-youssef@voguegrid.com', 'HASH_CUST_301', '+201223000015', 'Youssef', 'Ibrahim'),
  (16, 'c_mariam', 'c-mariam@voguegrid.com', 'HASH_CUST_302', '+201223000016', 'Mariam', 'El-Sayed'),
  (17, 'c_ali', 'c-ali@voguegrid.com', 'HASH_CUST_303', '+201223000017', 'Ali', 'Mansour'),
  (18, 'c_nour', 'c-nour@voguegrid.com', 'HASH_CUST_304', '+201223000018', 'Nour', 'Hossam'),
  (19, 'c_ziad', 'c-ziad@voguegrid.com', 'HASH_CUST_305', '+201223000019', 'Ziad', 'Ayman'),
  (20, 'c_hana', 'c-hana@voguegrid.com', 'HASH_CUST_306', '+201223000020', 'Hana', 'Shoukry'),
  (21, 'c_seif', 'c-seif@voguegrid.com', 'HASH_CUST_307', '+201223000021', 'Seif', 'El-Din'),
  (22, 'c_yasmin', 'c-yasmin@voguegrid.com', 'HASH_CUST_308', '+201223000022', 'Yasmin', 'Kamal'),
  (23, 'c_mohamed', 'c-mohamed@voguegrid.com', 'HASH_CUST_309', '+201223000023', 'Mohamed', 'Soliman'),
  (24, 'c_layla', 'c-layla@voguegrid.com', 'HASH_CUST_310', '+201223000024', 'Layla', 'Fouad'),
  (25, 'c_tamer', 'c-tamer@voguegrid.com', 'HASH_CUST_311', '+201223000025', 'Tamer', 'Badr'),
  (26, 'c_rana', 'c-rana@voguegrid.com', 'HASH_CUST_312', '+201223000026', 'Rana', 'Medhat'),
  (27, 'c_khaled', 'c-khaled@voguegrid.com', 'HASH_CUST_313', '+201223000027', 'Khaled', 'Younis'),
  (28, 'c_malak', 'c-malak@voguegrid.com', 'HASH_CUST_314', '+201223000028', 'Malak', 'Osama'),
  (29, 'c_amgad', 'c-amgad@voguegrid.com', 'HASH_CUST_315', '+201223000029', 'Amgad', 'Roushdy'),
  (30, 'c_sara', 'c-sara@voguegrid.com', 'HASH_CUST_316', '+201223000030', 'Sara', 'Helmy'),
  (31, 'c_mostafa', 'c-mostafa@voguegrid.com', 'HASH_CUST_317', '+201223000031', 'Mostafa', 'Gaber'),
  (32, 'c_habiba', 'c-habiba@voguegrid.com', 'HASH_CUST_318', '+201223000032', 'Habiba', 'Ezzat'),
  (33, 'c_hazem', 'c-hazem@voguegrid.com', 'HASH_CUST_319', '+201223000033', 'Hazem', 'Zaki'),
  (34, 'c_farah', 'c-farah@voguegrid.com', 'HASH_CUST_320', '+201223000034', 'Farah', 'Shawky'),
  (35, 'c_bassem', 'c-bassem@voguegrid.com', 'HASH_CUST_321', '+201223000035', 'Bassem', 'Riad'),
  (36, 'c_reem', 'c-reem@voguegrid.com', 'HASH_CUST_322', '+201223000036', 'Reem', 'Abdelaziz');
GO

-- 3. Administrator (4 rows)
INSERT INTO Administrator (Account_ID, Admin_Role) VALUES
  (1, 'Super Admin'),
  (2, 'Inventory Manager'),
  (3, 'Operations Admin'),
  (4, 'Finance Admin');
GO

-- 4. Sales_Associate (10 rows)
INSERT INTO Sales_Associate (Account_ID, Branch_ID, Employee_Code, Hire_Date) VALUES
  (5, 1, 101, '2023-03-15'),
  (6, 2, 102, '2023-06-01'),
  (7, 3, 103, '2023-09-10'),
  (8, 4, 104, '2024-01-20'),
  (9, 5, 105, '2024-04-05'),
  (10, 6, 106, '2024-07-12'),
  (11, 7, 107, '2024-11-01'),
  (12, 8, 108, '2025-02-18'),
  (13, 9, 109, '2025-06-25'),
  (14, 10, 110, '2025-10-08');
GO

-- 5. Customer (22 rows)
INSERT INTO Customer (Account_ID, Preferred_Size, Address_City, Address_Street, Building_No) VALUES
  (15, 'L', 'Cairo', 'Makram Ebeid St', '22'),
  (16, 'S', 'Giza', 'El Haram St', '105'),
  (17, 'M', 'Alexandria', 'Fouad St', '19'),
  (18, 'M', 'New Cairo', 'Teseen North St', '44A'),
  (19, 'XL', 'Cairo', 'Abbas El Akkad St', '61'),
  (20, 'XS', 'Giza', 'Sheikh Zayed Central', '12'),
  (21, 'L', 'Cairo', 'Road 9 Maadi', '33'),
  (22, 'S', 'Cairo', 'El Merghany St', '76'),
  (23, 'XXL', 'Mansoura', 'Toreel District', '8'),
  (24, 'M', 'Alexandria', 'Smouha Victor Emman', '41'),
  (25, 'L', 'Giza', 'Mohandessin Lebanon', '15'),
  (26, 'S', 'New Cairo', 'Rehab Group 42', '7'),
  (27, 'M', 'Cairo', 'Shubra St', '112'),
  (28, 'XS', 'Cairo', 'Zamalek 26th July', '9B'),
  (29, 'XL', 'Tanta', 'El Geish St', '30'),
  (30, 'M', 'Giza', 'Dokki Tahrir St', '54'),
  (31, 'L', 'Cairo', 'Gesr El Suez', '210'),
  (32, 'S', 'Alexandria', 'Stanley Bridge Rd', '16'),
  (33, 'M', 'New Cairo', 'Madinaty B6', '25'),
  (34, 'M', 'Cairo', 'Sheraton El Nasr', '48'),
  (35, 'XL', 'Giza', '6th October Dist 4', '83'),
  (36, 'S', 'Mansoura', 'El Mashaya St', '11');
GO

-- 6. Clothing_Item (24 rows)
INSERT INTO Clothing_Item (Item_ID, Item_Name, Category, Supplier, Base_Price, Gender) VALUES
  (1, 'Slim-Fit Oxford Cotton Shirt', 'Shirts', 'Nile Loom Textiles', 850.00, 'M'),
  (2, 'Tailored Linen Blazer', 'Jackets', 'Cairo Sartorial Co', 2450.00, 'M'),
  (3, 'Pleated Midi Chiffon Dress', 'Dresses', 'Alexandria Atelier', 1650.00, 'F'),
  (4, 'Stretch Selvedge Denim Jeans', 'Trousers', 'Delta Denim Works', 1150.00, 'M'),
  (5, 'High-Waist Wide-Leg Trousers', 'Trousers', 'Cairo Sartorial Co', 1290.00, 'F'),
  (6, 'Merino Crewneck Sweater', 'Knitwear', 'Mediterranean Knits', 1420.00, 'M'),
  (7, 'Ribbed Cashmere Cardigan', 'Knitwear', 'Mediterranean Knits', 1890.00, 'F'),
  (8, 'Waterproof Utility Parka', 'Outerwear', 'Nordic Thread Egypt', 2950.00, 'M'),
  (9, 'Belted Wool Trench Coat', 'Outerwear', 'Alexandria Atelier', 3200.00, 'F'),
  (10, 'Organic Pima Polo Shirt', 'Shirts', 'Nile Loom Textiles', 690.00, 'M'),
  (11, 'Silk Satin Wrap Blouse', 'Shirts', 'Alexandria Atelier', 1120.00, 'F'),
  (12, 'Performance Tech Joggers', 'Activewear', 'Pulse Athletics EG', 880.00, 'M'),
  (13, 'Sculpt Seamless Leggings', 'Activewear', 'Pulse Athletics EG', 760.00, 'F'),
  (14, 'Structured Chino Shorts', 'Trousers', 'Delta Denim Works', 640.00, 'M'),
  (15, 'Embroidered Linen Kaftan', 'Dresses', 'Nile Loom Textiles', 1980.00, 'F'),
  (16, 'Quilted Bomber Jacket', 'Jackets', 'Nordic Thread Egypt', 2150.00, 'M'),
  (17, 'Cropped Tweed Boucle Jacket', 'Jackets', 'Cairo Sartorial Co', 2380.00, 'F'),
  (18, 'Heavyweight Oversized Hoodie', 'Activewear', 'Pulse Athletics EG', 1050.00, 'M'),
  (19, 'Floral Tiered Maxi Dress', 'Dresses', 'Alexandria Atelier', 1740.00, 'F'),
  (20, 'Classic Twill Chinos', 'Trousers', 'Delta Denim Works', 980.00, 'M'),
  (21, 'Knit Turtleneck Top', 'Knitwear', 'Mediterranean Knits', 820.00, 'F'),
  (22, 'Brushed Flannel Overshirt', 'Shirts', 'Nile Loom Textiles', 1180.00, 'M'),
  (23, 'A-Line Denim Midi Skirt', 'Dresses', 'Delta Denim Works', 990.00, 'F'),
  (24, 'Tailored Double-Breasted Vest', 'Jackets', 'Cairo Sartorial Co', 1350.00, 'F');
GO

-- 7. Product_Variant (48 rows)
INSERT INTO Product_Variant (SKU, Item_ID, Color, Item_Size) VALUES
  ('VG-001-M-NAV', 1, 'Navy', 'M'),
  ('VG-001-L-WHI', 1, 'White', 'L'),
  ('VG-002-L-CHA', 2, 'Charcoal', 'L'),
  ('VG-002-M-BEI', 2, 'Beige', 'M'),
  ('VG-003-S-EME', 3, 'Emerald', 'S'),
  ('VG-003-M-BLU', 3, 'Blush', 'M'),
  ('VG-004-M-IND', 4, 'Indigo', 'M'),
  ('VG-004-XL-BLA', 4, 'Black', 'XL'),
  ('VG-005-S-CAM', 5, 'Camel', 'S'),
  ('VG-005-M-BLA', 5, 'Black', 'M'),
  ('VG-006-L-OLI', 6, 'Olive', 'L'),
  ('VG-006-M-BUR', 6, 'Burgundy', 'M'),
  ('VG-007-S-CRE', 7, 'Cream', 'S'),
  ('VG-007-M-MOC', 7, 'Mocha', 'M'),
  ('VG-008-XL-SLA', 8, 'Slate', 'XL'),
  ('VG-008-L-BLA', 8, 'Black', 'L'),
  ('VG-009-M-CAM', 9, 'Camel', 'M'),
  ('VG-009-S-NAV', 9, 'Navy', 'S'),
  ('VG-010-M-FOR', 10, 'Forest', 'M'),
  ('VG-010-L-SKY', 10, 'Sky', 'L'),
  ('VG-011-S-IVO', 11, 'Ivory', 'S'),
  ('VG-011-M-CHA', 11, 'Champagne', 'M'),
  ('VG-012-L-GRA', 12, 'Graphite', 'L'),
  ('VG-012-M-BLA', 12, 'Black', 'M'),
  ('VG-013-XS-PLU', 13, 'Plum', 'XS'),
  ('VG-013-S-BLA', 13, 'Black', 'S'),
  ('VG-014-M-KHA', 14, 'Khaki', 'M'),
  ('VG-014-L-NAV', 14, 'Navy', 'L'),
  ('VG-015-M-SAN', 15, 'Sand', 'M'),
  ('VG-015-L-TER', 15, 'Terracotta', 'L'),
  ('VG-016-L-BLA', 16, 'Black', 'L'),
  ('VG-016-XL-OLI', 16, 'Olive', 'XL'),
  ('VG-017-S-IVO', 17, 'Ivory', 'S'),
  ('VG-017-M-NOI', 17, 'Noir', 'M'),
  ('VG-018-XL-HEA', 18, 'Heather', 'XL'),
  ('VG-018-L-COB', 18, 'Cobalt', 'L'),
  ('VG-019-S-COR', 19, 'Coral', 'S'),
  ('VG-019-M-SAG', 19, 'Sage', 'M'),
  ('VG-020-M-STO', 20, 'Stone', 'M'),
  ('VG-020-L-NAV', 20, 'Navy', 'L'),
  ('VG-021-S-RUS', 21, 'Rust', 'S'),
  ('VG-021-M-BLA', 21, 'Black', 'M'),
  ('VG-022-L-PLA', 22, 'Plaid', 'L'),
  ('VG-022-XL-CHA', 22, 'Charcoal', 'XL'),
  ('VG-023-S-BLU', 23, 'Blue', 'S'),
  ('VG-023-M-BLA', 23, 'Black', 'M'),
  ('VG-024-S-OAT', 24, 'Oatmeal', 'S'),
  ('VG-024-M-ESP', 24, 'Espresso', 'M');
GO

-- 8. Stocks (60 rows)
INSERT INTO Stocks (Branch_ID, SKU, Quantity_In_Stock, Reorder_Threshold) VALUES
  (1, 'VG-001-M-NAV', 5, 8),
  (1, 'VG-001-L-WHI', 32, 10),
  (1, 'VG-002-L-CHA', 41, 12),
  (1, 'VG-002-M-BEI', 44, 8),
  (1, 'VG-003-S-EME', 23, 10),
  (1, 'VG-003-M-BLU', 9, 12),
  (2, 'VG-003-M-BLU', 4, 8),
  (2, 'VG-004-M-IND', 35, 10),
  (2, 'VG-004-XL-BLA', 44, 12),
  (2, 'VG-005-S-CAM', 47, 8),
  (2, 'VG-005-M-BLA', 26, 10),
  (2, 'VG-006-L-OLI', 35, 12),
  (3, 'VG-006-L-OLI', 3, 8),
  (3, 'VG-006-M-BUR', 38, 10),
  (3, 'VG-007-S-CRE', 47, 12),
  (3, 'VG-007-M-MOC', 20, 8),
  (3, 'VG-008-XL-SLA', 29, 10),
  (3, 'VG-008-L-BLA', 7, 12),
  (4, 'VG-008-L-BLA', 2, 8),
  (4, 'VG-009-M-CAM', 41, 10),
  (4, 'VG-009-S-NAV', 50, 12),
  (4, 'VG-010-M-FOR', 23, 8),
  (4, 'VG-010-L-SKY', 32, 10),
  (4, 'VG-011-S-IVO', 41, 12),
  (5, 'VG-011-S-IVO', 6, 8),
  (5, 'VG-011-M-CHA', 44, 10),
  (5, 'VG-012-L-GRA', 53, 12),
  (5, 'VG-012-M-BLA', 26, 8),
  (5, 'VG-013-XS-PLU', 35, 10),
  (5, 'VG-013-S-BLA', 10, 12),
  (6, 'VG-013-S-BLA', 5, 8),
  (6, 'VG-014-M-KHA', 47, 10),
  (6, 'VG-014-L-NAV', 26, 12),
  (6, 'VG-015-M-SAN', 29, 8),
  (6, 'VG-015-L-TER', 38, 10),
  (6, 'VG-016-L-BLA', 47, 12),
  (7, 'VG-016-L-BLA', 4, 8),
  (7, 'VG-016-XL-OLI', 50, 10),
  (7, 'VG-017-S-IVO', 29, 12),
  (7, 'VG-017-M-NOI', 32, 8),
  (7, 'VG-018-XL-HEA', 41, 10),
  (7, 'VG-018-L-COB', 8, 12),
  (8, 'VG-018-L-COB', 3, 8),
  (8, 'VG-019-S-COR', 23, 10),
  (8, 'VG-019-M-SAG', 32, 12),
  (8, 'VG-020-M-STO', 35, 8),
  (8, 'VG-020-L-NAV', 44, 10),
  (8, 'VG-021-S-RUS', 53, 12),
  (9, 'VG-021-S-RUS', 2, 8),
  (9, 'VG-021-M-BLA', 26, 10),
  (9, 'VG-022-L-PLA', 35, 12),
  (9, 'VG-022-XL-CHA', 38, 8),
  (9, 'VG-023-S-BLU', 47, 10),
  (9, 'VG-023-M-BLA', 6, 12),
  (10, 'VG-023-M-BLA', 6, 8),
  (10, 'VG-024-S-OAT', 29, 10),
  (10, 'VG-024-M-ESP', 38, 12),
  (10, 'VG-001-M-NAV', 41, 8),
  (10, 'VG-001-L-WHI', 50, 10),
  (10, 'VG-002-L-CHA', 29, 12);
GO

-- 9. Payment (25 rows)
INSERT INTO Payment (Payment_ID, Payment_Date, Amount_Paid, Payment_Method) VALUES
  (1001, '2026-11-01 10:30:00', 2550.00, 'Cash'),
  (1002, '2026-11-02 13:41:00', 12250.00, 'Cash on Delivery'),
  (1003, '2026-11-03 16:52:00', 6600.00, 'Visa'),
  (1004, '2026-11-04 20:03:00', 3450.00, 'Mastercard'),
  (1005, '2026-11-05 13:14:00', 6450.00, 'Meeza'),
  (1006, '2026-11-06 16:25:00', 5680.00, 'Vodafone Cash'),
  (1007, '2026-11-07 18:36:00', 5670.00, 'Orange Cash'),
  (1008, '2026-11-08 11:47:00', 14750.00, 'e& Cash'),
  (1009, '2026-11-09 14:58:00', 12800.00, 'WE Pay'),
  (1010, '2026-11-10 18:09:00', 2070.00, 'InstaPay'),
  (1011, '2026-11-11 11:20:00', 5600.00, 'Bank Transfer'),
  (1012, '2026-11-12 13:31:00', 3520.00, 'Fawry'),
  (1013, '2026-11-13 16:42:00', 2280.00, 'Apple Pay'),
  (1014, '2026-11-14 19:53:00', 3200.00, 'Buy Now Pay Later'),
  (1015, '2026-11-15 13:04:00', 7920.00, 'Cash'),
  (1016, '2026-11-16 16:15:00', 6450.00, 'Cash on Delivery'),
  (1017, '2026-11-17 19:26:00', 11900.00, 'Visa'),
  (1018, '2026-11-18 11:37:00', 3150.00, 'Mastercard'),
  (1019, '2026-11-19 14:48:00', 1740.00, 'Meeza'),
  (1020, '2026-11-20 17:59:00', 1960.00, 'Vodafone Cash'),
  (1021, '2026-11-21 11:10:00', 2460.00, 'Orange Cash'),
  (1022, '2026-11-22 14:21:00', 1180.00, 'e& Cash'),
  (1023, '2026-11-23 16:32:00', 1980.00, 'WE Pay'),
  (1024, '2026-11-24 19:43:00', 4050.00, 'InstaPay'),
  (1025, '2026-11-25 12:54:00', 850.00, 'Bank Transfer');
GO

-- 10. Customer_Order (25 rows)
INSERT INTO Customer_Order (Order_ID, Order_Date, Total_Amount, Order_Type, Order_Status, Customer_ID, Branch_ID, Payment_ID, Sales_Associate_ID) VALUES
  (5001, '2026-11-01 10:30:00', 2550.00, 'Online', 'Delivered', 15, 1, 1001, 5),
  (5002, '2026-11-02 13:41:00', 12250.00, 'In-Store', 'Delivered', 16, 2, 1002, 6),
  (5003, '2026-11-03 16:52:00', 6600.00, 'Online', 'Delivered', 17, 3, 1003, 7),
  (5004, '2026-11-04 20:03:00', 3450.00, 'In-Store', 'Delivered', 18, 4, 1004, 8),
  (5005, '2026-11-05 13:14:00', 6450.00, 'Online', 'Delivered', 19, 5, 1005, 9),
  (5006, '2026-11-06 16:25:00', 5680.00, 'In-Store', 'Delivered', 20, 6, 1006, 10),
  (5007, '2026-11-07 18:36:00', 5670.00, 'Online', 'Delivered', 21, 7, 1007, 11),
  (5008, '2026-11-08 11:47:00', 14750.00, 'In-Store', 'Delivered', 22, 8, 1008, 12),
  (5009, '2026-11-09 14:58:00', 12800.00, 'Online', 'Delivered', 23, 9, 1009, 13),
  (5010, '2026-11-10 18:09:00', 2070.00, 'In-Store', 'Delivered', 24, 10, 1010, 14),
  (5011, '2026-11-11 11:20:00', 5600.00, 'Online', 'Shipped', 25, 1, 1011, 5),
  (5012, '2026-11-12 13:31:00', 3520.00, 'In-Store', 'Shipped', 26, 2, 1012, 6),
  (5013, '2026-11-13 16:42:00', 2280.00, 'Online', 'Shipped', 27, 3, 1013, 7),
  (5014, '2026-11-14 19:53:00', 3200.00, 'In-Store', 'Shipped', 28, 4, 1014, 8),
  (5015, '2026-11-15 13:04:00', 7920.00, 'Online', 'Shipped', 29, 5, 1015, 9),
  (5016, '2026-11-16 16:15:00', 6450.00, 'In-Store', 'Processing', 30, 6, 1016, 10),
  (5017, '2026-11-17 19:26:00', 11900.00, 'Online', 'Processing', 31, 7, 1017, 11),
  (5018, '2026-11-18 11:37:00', 3150.00, 'In-Store', 'Processing', 32, 8, 1018, 12),
  (5019, '2026-11-19 14:48:00', 1740.00, 'Online', 'Processing', 33, 9, 1019, 13),
  (5020, '2026-11-20 17:59:00', 1960.00, 'In-Store', 'Pending', 34, 10, 1020, 14),
  (5021, '2026-11-21 11:10:00', 2460.00, 'Online', 'Pending', 35, 1, 1021, 5),
  (5022, '2026-11-22 14:21:00', 1180.00, 'In-Store', 'Pending', 36, 2, 1022, 6),
  (5023, '2026-11-23 16:32:00', 1980.00, 'Online', 'Pending', 15, 3, 1023, 7),
  (5024, '2026-11-24 19:43:00', 4050.00, 'In-Store', 'Cancelled', 16, 4, 1024, 8),
  (5025, '2026-11-25 12:54:00', 850.00, 'Online', 'Cancelled', 17, 5, 1025, 9);
GO

-- 11. Order_Item (42 rows)
INSERT INTO Order_Item (Order_ID, SKU, Quantity, Unit_Price) VALUES
  (5001, 'VG-001-M-NAV', 1, 850.00),
  (5001, 'VG-001-L-WHI', 2, 850.00),
  (5002, 'VG-002-L-CHA', 2, 2450.00),
  (5002, 'VG-002-M-BEI', 3, 2450.00),
  (5003, 'VG-003-S-EME', 3, 1650.00),
  (5003, 'VG-003-M-BLU', 1, 1650.00),
  (5004, 'VG-004-M-IND', 1, 1150.00),
  (5004, 'VG-004-XL-BLA', 2, 1150.00),
  (5005, 'VG-005-S-CAM', 2, 1290.00),
  (5005, 'VG-005-M-BLA', 3, 1290.00),
  (5006, 'VG-006-L-OLI', 3, 1420.00),
  (5006, 'VG-006-M-BUR', 1, 1420.00),
  (5007, 'VG-007-S-CRE', 1, 1890.00),
  (5007, 'VG-007-M-MOC', 2, 1890.00),
  (5008, 'VG-008-XL-SLA', 2, 2950.00),
  (5008, 'VG-008-L-BLA', 3, 2950.00),
  (5009, 'VG-009-M-CAM', 3, 3200.00),
  (5009, 'VG-009-S-NAV', 1, 3200.00),
  (5010, 'VG-010-M-FOR', 1, 690.00),
  (5010, 'VG-010-L-SKY', 2, 690.00),
  (5011, 'VG-011-S-IVO', 2, 1120.00),
  (5011, 'VG-011-M-CHA', 3, 1120.00),
  (5012, 'VG-012-L-GRA', 3, 880.00),
  (5012, 'VG-012-M-BLA', 1, 880.00),
  (5013, 'VG-013-XS-PLU', 1, 760.00),
  (5013, 'VG-013-S-BLA', 2, 760.00),
  (5014, 'VG-014-M-KHA', 2, 640.00),
  (5014, 'VG-014-L-NAV', 3, 640.00),
  (5015, 'VG-015-M-SAN', 3, 1980.00),
  (5015, 'VG-015-L-TER', 1, 1980.00),
  (5016, 'VG-016-L-BLA', 1, 2150.00),
  (5016, 'VG-016-XL-OLI', 2, 2150.00),
  (5017, 'VG-017-S-IVO', 2, 2380.00),
  (5017, 'VG-017-M-NOI', 3, 2380.00),
  (5018, 'VG-018-XL-HEA', 3, 1050.00),
  (5019, 'VG-019-S-COR', 1, 1740.00),
  (5020, 'VG-020-M-STO', 2, 980.00),
  (5021, 'VG-021-S-RUS', 3, 820.00),
  (5022, 'VG-022-L-PLA', 1, 1180.00),
  (5023, 'VG-023-S-BLU', 2, 990.00),
  (5024, 'VG-024-S-OAT', 3, 1350.00),
  (5025, 'VG-001-M-NAV', 1, 850.00);
GO

-- 12. Return_Exchange (20 rows)
INSERT INTO Return_Exchange (Return_ID, Request_Type, Request_Status, Reason, Quantity, Order_ID, SKU, Handled_By) VALUES
  (8001, 'Return', 'Pending', 'Size runs slightly small; requesting next size up', 1, 5001, 'VG-001-M-NAV', 5),
  (8002, 'Exchange', 'Pending', 'Color looked lighter online than in person', 1, 5001, 'VG-001-L-WHI', 5),
  (8003, 'Return', 'Pending', 'Minor loose stitch along sleeve cuff', 1, 5002, 'VG-002-L-CHA', 6),
  (8004, 'Exchange', 'Pending', 'Changed preference after trying at home', 1, 5002, 'VG-002-M-BEI', 6),
  (8005, 'Return', 'Pending', 'Requested exchange for alternate color variant', 1, 5003, 'VG-003-S-EME', 7),
  (8006, 'Exchange', 'Pending', 'Gift duplicate — unopened with tags attached', 1, 5003, 'VG-003-M-BLU', 7),
  (8007, 'Return', 'Approved', 'Fit too relaxed around shoulders', 1, 5004, 'VG-004-M-IND', 8),
  (8008, 'Exchange', 'Approved', 'Zipper slightly stiff on arrival', 1, 5004, 'VG-004-XL-BLA', 8),
  (8009, 'Return', 'Approved', 'Prefer warmer fabric weight for winter', 1, 5005, 'VG-005-S-CAM', 9),
  (8010, 'Exchange', 'Approved', 'Swapping for matching trouser size', 1, 5005, 'VG-005-M-BLA', 9),
  (8011, 'Return', 'Approved', 'Size runs slightly small; requesting next size up', 1, 5006, 'VG-006-L-OLI', 10),
  (8012, 'Exchange', 'Completed', 'Color looked lighter online than in person', 1, 5006, 'VG-006-M-BUR', 10),
  (8013, 'Return', 'Completed', 'Minor loose stitch along sleeve cuff', 1, 5007, 'VG-007-S-CRE', 11),
  (8014, 'Exchange', 'Completed', 'Changed preference after trying at home', 1, 5007, 'VG-007-M-MOC', 11),
  (8015, 'Return', 'Completed', 'Requested exchange for alternate color variant', 1, 5008, 'VG-008-XL-SLA', 12),
  (8016, 'Exchange', 'Completed', 'Gift duplicate — unopened with tags attached', 1, 5008, 'VG-008-L-BLA', 12),
  (8017, 'Return', 'Rejected', 'Fit too relaxed around shoulders', 1, 5009, 'VG-009-M-CAM', 13),
  (8018, 'Exchange', 'Rejected', 'Zipper slightly stiff on arrival', 1, 5009, 'VG-009-S-NAV', 13),
  (8019, 'Return', 'Rejected', 'Prefer warmer fabric weight for winter', 1, 5010, 'VG-010-M-FOR', 14),
  (8020, 'Exchange', 'Rejected', 'Swapping for matching trouser size', 1, 5010, 'VG-010-L-SKY', 14);
GO

-- 13. Review (24 rows)
INSERT INTO Review (Review_ID, Rating_Stars, Comment_Text, Customer_ID, Item_ID) VALUES
  (9001, 5, 'Superb fabric quality and sharp tailoring right out of the box.', 15, 1),
  (9002, 4, 'Fits true to size and breathes well during Cairo afternoons.', 16, 2),
  (9003, 5, 'Beautiful drape and vibrant color; received multiple compliments.', 17, 3),
  (9004, 4, 'Solid denim weight with comfortable stretch for daily wear.', 18, 4),
  (9005, 5, 'Flattering cut and effortless to dress up or down.', 19, 5),
  (9006, 4, 'Soft wool knit that keeps warmth without feeling bulky.', 20, 6),
  (9007, 5, 'Luxurious feel and clean stitching on the buttons.', 21, 7),
  (9008, 3, 'Great waterproofing, though sleeves run slightly long.', 22, 8),
  (9009, 5, 'Timeless silhouette and substantial wool blend.', 23, 9),
  (9010, 4, 'Reliable everyday polo; holds shape nicely after washing.', 24, 10),
  (9011, 5, 'Silky finish and elegant neckline for evening outings.', 25, 11),
  (9012, 4, 'Very comfortable waistband and deep zip pockets.', 26, 12),
  (9013, 5, 'Zero transparency and supportive fit during workouts.', 27, 13),
  (9014, 3, 'Good casual shorts, slightly stiffer fabric before first wash.', 28, 14),
  (9015, 5, 'Intricate embroidery and airy linen ideal for warm evenings.', 29, 15),
  (9016, 4, 'Warm quilted lining and smooth metal zipper.', 30, 16),
  (9017, 5, 'Structured shoulders give it a boutique couture look.', 31, 17),
  (9018, 4, 'Cozy heavyweight fleece; color stayed rich after wash.', 32, 18),
  (9019, 5, 'Effortless summer dress with lovely movement.', 33, 19),
  (9020, 4, 'Smart-casual staple; pairs easily with loafers or sneakers.', 34, 20),
  (9021, 5, 'Soft ribbed neck that never feels tight.', 35, 21),
  (9022, 4, 'Great layering overshirt for transitional weather.', 36, 22),
  (9023, 3, 'Nice denim shade, had to exchange one size up.', 15, 23),
  (9024, 5, 'Polished vest that elevates simple shirts immediately.', 16, 24);
GO

-- Verify all 13 tables
SELECT 'Store_Branch'    AS TableName, COUNT(*) AS Total_Rows FROM Store_Branch
UNION ALL SELECT 'Account',          COUNT(*) FROM Account
UNION ALL SELECT 'Administrator',    COUNT(*) FROM Administrator
UNION ALL SELECT 'Sales_Associate',  COUNT(*) FROM Sales_Associate
UNION ALL SELECT 'Customer',         COUNT(*) FROM Customer
UNION ALL SELECT 'Clothing_Item',    COUNT(*) FROM Clothing_Item
UNION ALL SELECT 'Product_Variant',  COUNT(*) FROM Product_Variant
UNION ALL SELECT 'Stocks',           COUNT(*) FROM Stocks
UNION ALL SELECT 'Payment',          COUNT(*) FROM Payment
UNION ALL SELECT 'Customer_Order',   COUNT(*) FROM Customer_Order
UNION ALL SELECT 'Order_Item',       COUNT(*) FROM Order_Item
UNION ALL SELECT 'Return_Exchange',  COUNT(*) FROM Return_Exchange
UNION ALL SELECT 'Review',           COUNT(*) FROM Review;
GO