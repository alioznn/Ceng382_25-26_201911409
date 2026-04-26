# CENG 382 Labwork Project

This project was developed for CENG 382 labwork using ASP.NET Core MVC, Entity Framework Core, SQL Server, Bootstrap, and JavaScript.

## Project Features

### Week 1 - Student Grade Table
- Student grade table
- Midterm and final grade input
- Letter grade calculation
- Weighted formula: 40% Midterm + 60% Final

### Week 2 - Register and Login
- Register page
- Login page
- User information stored in SQL Server database
- Profile photo upload
- Registered users list

### Week 3 - Gallery and Carousel
- Registered users table
- JavaScript folder gallery using FileReader
- C# image upload method
- Images stored in database as byte array
- Images displayed using Base64 conversion
- Security analysis card

### Week 4 - Shippers Contact Info
- Shipper model
- ContactInfo model
- One-to-many relationship between Shipper and ContactInfo
- Add shipper
- Add contact information
- Edit contact information
- Soft delete using IsActive boolean
- Hard delete from database

## Technologies Used

- ASP.NET Core MVC
- C#
- Entity Framework Core
- SQL Server LocalDB
- Bootstrap
- JavaScript
- HTML / CSS
- Git / GitHub

## Database

The project uses Entity Framework Core migrations.

Main tables:
- Users
- Images
- Shippers
- ContactInfos

## Security Analysis

The project includes a security analysis card explaining a vulnerability:
- Passwords are stored in plain text.
- This is intentionally not fixed in order to demonstrate the security risk.
- In a real-world system, passwords should be hashed before being stored.

## How to Run

1. Clone the repository.
2. Open the solution in Visual Studio.
3. Restore NuGet packages.
4. Run database migrations:

```bash
dotnet ef database update
