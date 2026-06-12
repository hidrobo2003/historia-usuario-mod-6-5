# Diagrama de clases

```mermaid
classDiagram
    class ApplicationUser {
        +string FullName
        +DateTime CreatedAtUtc
    }

    class Customer {
        +int Id
        +string DocumentNumber
        +string BusinessName
        +string ContactName
        +string Email
        +string Phone
        +string Address
        +int? Age
        +bool IsActive
        +string ApplicationUserId
    }

    class Product {
        +int Id
        +string Sku
        +string Name
        +string Description
        +decimal UnitPrice
        +decimal Stock
        +bool IsActive
    }

    class Sale {
        +int Id
        +string Number
        +DateTime SaleDateUtc
        +SaleStatus Status
        +int CustomerId
        +string CreatedByUserId
        +decimal Subtotal
        +decimal Tax
        +decimal Total
    }

    class SaleItem {
        +int Id
        +int SaleId
        +int ProductId
        +decimal Quantity
        +decimal UnitPrice
        +decimal Discount
        +decimal LineTotal
    }

    class ApplicationDbContext {
        +DbSet~Customer~ Customers
        +DbSet~Product~ Products
        +DbSet~Sale~ Sales
        +DbSet~SaleItem~ SaleItems
    }

    ApplicationUser "1" --> "0..1" Customer
    ApplicationUser "1" --> "many" Sale
    Customer "1" --> "many" Sale
    Sale "1" --> "many" SaleItem
    Product "1" --> "many" SaleItem
    ApplicationDbContext ..> Customer
    ApplicationDbContext ..> Product
    ApplicationDbContext ..> Sale
    ApplicationDbContext ..> SaleItem
```

## Alcance

- `ApplicationDbContext` centraliza el modelo persistente.
- `ApplicationUser` extiende Identity para almacenar nombre completo y fecha de alta.
- `Customer`, `Product`, `Sale` y `SaleItem` representan el dominio operativo del negocio.
