# Modelo entidad-relacion

```mermaid
erDiagram
    AspNetUsers {
        string Id PK
        string UserName
        string Email
        string FullName
        datetime CreatedAtUtc
    }

    AspNetRoles {
        string Id PK
        string Name
    }

    Customers {
        int Id PK
        string DocumentNumber
        string BusinessName
        string ContactName
        string Email
        string Phone
        string Address
        int Age
        bool IsActive
        string ApplicationUserId FK
    }

    Products {
        int Id PK
        string Sku
        string Name
        string Description
        decimal UnitPrice
        decimal Stock
        bool IsActive
    }

    Sales {
        int Id PK
        string Number
        datetime SaleDateUtc
        int Status
        int CustomerId FK
        string CreatedByUserId FK
        decimal Subtotal
        decimal Tax
        decimal Total
    }

    SaleItems {
        int Id PK
        int SaleId FK
        int ProductId FK
        decimal Quantity
        decimal UnitPrice
        decimal Discount
        decimal LineTotal
    }

    AspNetUsers ||--o| Customers : "optional"
    AspNetUsers ||--o{ Sales : "creates"
    Customers ||--o{ Sales : "has"
    Sales ||--o{ SaleItems : "contains"
    Products ||--o{ SaleItems : "used in"
```

## Relaciones clave

- Un cliente puede tener cero o muchas ventas.
- Una venta pertenece a un cliente y a un usuario administrador que la crea.
- Una venta tiene uno o muchos detalles.
- Un producto puede aparecer en muchos detalles de venta.
- Un cliente puede estar vinculado opcionalmente a un usuario Identity.
