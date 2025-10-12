# Split Payment Microservice 💰

Mikroserwis do obsługi rozdzielonych płatności (split payment) z możliwością podziału procentowego lub niestandardowego.

## 🚀 Funkcjonalności

- ✅ **Podział procentowy**: Automatyczna kalkulacja kwot na podstawie procentów dla każdego użytkownika
- ✅ **Podział niestandardowy**: Określenie konkretnych kwot dla każdego użytkownika (np. Maciej 10.39 zł, Grzegorz 9.99 zł, Karol 6.00 zł)
- ✅ **Walidacja**: Sprawdzanie poprawności danych przed zapisem
- ✅ **Generowanie URL płatności**: Automatyczne tworzenie linku do frontendu dla każdej transakcji
- ✅ **Persystencja**: Zapis wszystkich transakcji w bazie danych SQLite
- ✅ **API dokumentacja**: Swagger UI z **interaktywnymi przykładami** do testowania
- ✅ **Auto-migracja**: Baza danych tworzona automatycznie przy pierwszym uruchomieniu
- ✅ **Zero konfiguracji**: Działa out-of-the-box, nie wymaga SQL Servera

## 📋 Wymagania

- .NET 8.0 SDK
- Visual Studio 2022 / VS Code / Rider (opcjonalnie)

## ⚡ Szybki start

```bash
# 1. Przejdź do folderu projektu
cd ProjektZespolowy.SplitPayment

# 2. Przywróć pakiety i uruchom
dotnet restore
dotnet run
```

**To wszystko!** 🎉

- Baza SQLite zostanie utworzona automatycznie jako plik `splitpayment_dev.db`
- Swagger UI dostępny pod: **https://localhost:5001/swagger**

## 🎯 Testowanie w Swagger UI

1. Otwórz https://localhost:5001/swagger
2. Kliknij na endpoint **POST /api/splitpayment**
3. Kliknij **"Try it out"**
4. **W polu Request body** zobaczysz listę rozwijaną z przykładami:
   - **Przykład 1**: Podział procentowy - Kolacja w restauracji (40%, 35%, 25%)
   - **Przykład 2**: Podział niestandardowy - Zakupy spożywcze (10.39, 9.99, 6.00 zł)
   - **Przykład 3**: Podział 50/50 - Wyjście do kina
   - **Przykład 4**: Prezent grupowy - 5 osób z różnymi kwotami

5. Wybierz przykład i kliknij **"Execute"**!

## 📚 Endpointy API

### 1. Utwórz Split Payment
**POST** `/api/splitpayment`

Tworzy nową transakcję split payment.

#### Scenariusz A: Podział procentowy (SplitType = 0)

System automatycznie kalkuluje kwoty na podstawie procentów.

**Request:**
```json
{
  "totalAmount": 100.00,
  "currency": "PLN",
  "splitType": 0,
  "description": "Kolacja w restauracji",
  "users": [
    {
      "userId": "user-1",
      "userName": "Maciej",
      "userEmail": "maciej@example.com",
      "percentage": 40.00
    },
    {
      "userId": "user-2",
      "userName": "Grzegorz",
      "userEmail": "grzegorz@example.com",
      "percentage": 35.00
    },
    {
      "userId": "user-3",
      "userName": "Karol",
      "userEmail": "karol@example.com",
      "percentage": 25.00
    }
  ]
}
```

**Response (201 Created):**
```json
{
  "requestId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "totalAmount": 100.00,
  "currency": "PLN",
  "splitType": 0,
  "description": "Kolacja w restauracji",
  "status": 0,
  "createdAt": "2025-10-11T10:30:00Z",
  "paymentUrl": "http://localhost:5173/payment/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userPayments": [
    {
      "id": "guid-1",
      "userId": "user-1",
      "userName": "Maciej",
      "userEmail": "maciej@example.com",
      "amount": 40.00,
      "percentage": 40.00,
      "status": 0
    },
    {
      "id": "guid-2",
      "userId": "user-2",
      "userName": "Grzegorz",
      "userEmail": "grzegorz@example.com",
      "amount": 35.00,
      "percentage": 35.00,
      "status": 0
    },
    {
      "id": "guid-3",
      "userId": "user-3",
      "userName": "Karol",
      "userEmail": "karol@example.com",
      "amount": 25.00,
      "percentage": 25.00,
      "status": 0
    }
  ]
}
```

#### Scenariusz B: Podział niestandardowy (SplitType = 1)

Użytkownik samodzielnie określa dokładne kwoty dla każdego uczestnika.

**Request:**
```json
{
  "totalAmount": 26.38,
  "currency": "PLN",
  "splitType": 1,
  "description": "Zakupy spożywcze",
  "users": [
    {
      "userId": "user-1",
      "userName": "Maciej",
      "userEmail": "maciej@example.com",
      "amount": 10.39
    },
    {
      "userId": "user-2",
      "userName": "Grzegorz",
      "userEmail": "grzegorz@example.com",
      "amount": 9.99
    },
    {
      "userId": "user-3",
      "userName": "Karol",
      "userEmail": "karol@example.com",
      "amount": 6.00
    }
  ]
}
```

**Response (201 Created):**
```json
{
  "requestId": "4fb96f75-6828-5673-c4gd-3d074g77bgb7",
  "totalAmount": 26.38,
  "currency": "PLN",
  "splitType": 1,
  "description": "Zakupy spożywcze",
  "status": 0,
  "createdAt": "2025-10-11T10:35:00Z",
  "paymentUrl": "http://localhost:5173/payment/4fb96f75-6828-5673-c4gd-3d074g77bgb7",
  "userPayments": [
    {
      "id": "guid-4",
      "userId": "user-1",
      "userName": "Maciej",
      "userEmail": "maciej@example.com",
      "amount": 10.39,
      "percentage": null,
      "status": 0
    },
    {
      "id": "guid-5",
      "userId": "user-2",
      "userName": "Grzegorz",
      "userEmail": "grzegorz@example.com",
      "amount": 9.99,
      "percentage": null,
      "status": 0
    },
    {
      "id": "guid-6",
      "userId": "user-3",
      "userName": "Karol",
      "userEmail": "karol@example.com",
      "amount": 6.00,
      "percentage": null,
      "status": 0
    }
  ]
}
```

### 2. Pobierz Split Payment
**GET** `/api/splitpayment/{id}`

Zwraca szczegóły istniejącego split payment.

### 3. Waliduj Split Payment
**POST** `/api/splitpayment/validate`

Sprawdza poprawność danych bez tworzenia rekordu w bazie - przydatne do testowania.

## 📊 Enumeracje

### SplitType
- `0` - **Percentage** (podział procentowy)
- `1` - **Custom** (podział niestandardowy)

### PaymentStatus
- `0` - Pending
- `1` - Processing
- `2` - Completed
- `3` - Failed
- `4` - Cancelled

### UserPaymentStatus
- `0` - Pending
- `1` - Paid
- `2` - Failed
- `3` - Refunded

## ✅ Walidacja

### Podział procentowy (SplitType = 0):
- ✔️ Suma procentów musi wynosić dokładnie 100%
- ✔️ Każdy procent musi być > 0 i ≤ 100
- ✔️ Pole `percentage` jest wymagane dla każdego użytkownika

### Podział niestandardowy (SplitType = 1):
- ✔️ Suma kwot użytkowników musi równać się `totalAmount`
- ✔️ Każda kwota musi być > 0
- ✔️ Pole `amount` jest wymagane dla każdego użytkownika

### Wspólne walidacje:
- ✔️ `totalAmount` musi być > 0
- ✔️ Wymagany przynajmniej jeden użytkownik
- ✔️ Dla każdego użytkownika wymagane: `userId`, `userName`, `userEmail`

## 📁 Struktura projektu

```
ProjektZespolowy.SplitPayment/
├── Controllers/
│   └── SplitPaymentController.cs      # Endpointy API z adnotacjami Swagger
├── Data/
│   └── SplitPaymentDbContext.cs       # Kontekst Entity Framework (SQLite)
├── DTOs/
│   ├── CreateSplitPaymentRequestDto.cs
│   ├── SplitPaymentResponseDto.cs
│   └── ValidationErrorResponse.cs
├── Models/
│   ├── SplitPaymentRequest.cs         # Model główny
│   └── UserPayment.cs                 # Model płatności użytkownika
├── Services/
│   ├── ISplitPaymentService.cs
│   └── SplitPaymentService.cs         # Logika biznesowa i kalkulacje
├── Swagger/
│   └── SplitPaymentExamples.cs        # Przykłady dla Swagger UI
├── Program.cs                         # Konfiguracja aplikacji
├── appsettings.json                   # Konfiguracja
└── splitpayment_dev.db               # Baza SQLite (tworzona automatycznie)
```

## ⚙️ Konfiguracja

### Connection String (SQLite)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=splitpayment_dev.db"
  }
}
```

### Frontend URL
```json
{
  "FrontendUrl": "http://localhost:5173"
}
```

URL frontendu używany do generowania linków płatności: `{FrontendUrl}/payment/{requestId}`

## 🌐 CORS

Domyślnie mikroserwis akceptuje requesty z:
- `http://localhost:5173` (development)
- `https://localhost:5173` (production)

Aby zmienić URL frontendu, zaktualizuj `FrontendUrl` w `appsettings.json` i `appsettings.Development.json`.

## 🔄 Przykładowy flow użycia

1. **Frontend** wysyła POST request do `/api/splitpayment` z danymi użytkowników i kwotami
2. **Backend** waliduje dane (suma procentów = 100% lub suma kwot = totalAmount)
3. **System** kalkuluje kwoty (jeśli podział procentowy) - ostatni użytkownik dostaje różnicę zaokrąglenia
4. **Dane** są zapisywane do bazy SQLite przez EF Core
5. **Generowany** jest unikalny URL płatności
6. **Zwracana** jest odpowiedź z pełnymi szczegółami i URL
7. **Frontend** przekierowuje użytkowników do strony płatności używając zwróconego URL

## 🧪 Testowanie z cURL

### Podział procentowy:
```bash
curl -X POST https://localhost:5001/api/splitpayment \
  -H "Content-Type: application/json" \
  -d '{
    "totalAmount": 100.00,
    "currency": "PLN",
    "splitType": 0,
    "description": "Test payment",
    "users": [
      {
        "userId": "1",
        "userName": "Maciej",
        "userEmail": "maciej@test.com",
        "percentage": 50.00
      },
      {
        "userId": "2",
        "userName": "Grzegorz",
        "userEmail": "grzegorz@test.com",
        "percentage": 50.00
      }
    ]
  }'
```

### Podział niestandardowy:
```bash
curl -X POST https://localhost:5001/api/splitpayment \
  -H "Content-Type: application/json" \
  -d '{
    "totalAmount": 26.38,
    "currency": "PLN",
    "splitType": 1,
    "description": "Test custom split",
    "users": [
      {
        "userId": "1",
        "userName": "Maciej",
        "userEmail": "maciej@test.com",
        "amount": 10.39
      },
      {
        "userId": "2",
        "userName": "Grzegorz",
        "userEmail": "grzegorz@test.com",
        "amount": 9.99
      },
      {
        "userId": "3",
        "userName": "Karol",
        "userEmail": "karol@test.com",
        "amount": 6.00
      }
    ]
  }'
```

## 🔧 Baza danych

### SQLite
- **Development**: `splitpayment_dev.db`
- **Production**: `splitpayment.db`

Baza jest tworzona automatycznie przy pierwszym uruchomieniu aplikacji (auto-migracja w [Program.cs](ProjektZespolowy.SplitPayment/Program.cs:93-96)).

### Ręczne zarządzanie migracjami (opcjonalnie)

```bash
# Instalacja narzędzi EF Core
dotnet tool install --global dotnet-ef

# Utworzenie nowej migracji
dotnet ef migrations add MigrationName

# Aktualizacja bazy danych
dotnet ef database update

# Usunięcie ostatniej migracji
dotnet ef migrations remove
```

## 💡 Użyte technologie

- **.NET 8.0** - Framework
- **ASP.NET Core Web API** - REST API
- **Entity Framework Core 8.0** - ORM
- **SQLite** - Baza danych
- **Swagger/OpenAPI** - Dokumentacja API
- **Swashbuckle.AspNetCore.Filters** - Interaktywne przykłady w Swagger
- **FluentValidation** - Walidacja (gotowe do rozszerzenia)

## 📝 Licencja

MIT

---

**Gotowe do testowania!** Uruchom `dotnet run` i otwórz Swagger UI pod https://localhost:5001/swagger 🚀
