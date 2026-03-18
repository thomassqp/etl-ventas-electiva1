-- ============================================================
--  TABLA DE STAGING – STG_VENTAS
--  Se ejecuta en la misma base de datos dw_ventas
--  antes de correr el Worker Service por primera vez.
-- ============================================================

USE dw_ventas;
GO

CREATE TABLE dbo.STG_VENTAS (
    id_stg          BIGINT          NOT NULL IDENTITY(1,1),
    NumeroFactura   NVARCHAR(50)    NOT NULL,
    LineaFactura    SMALLINT        NOT NULL,
    CodigoProducto  NVARCHAR(50)    NOT NULL,
    NombreProducto  NVARCHAR(200)   NOT NULL,
    Categoria       NVARCHAR(100)   NOT NULL,
    CodigoCliente   NVARCHAR(50)    NOT NULL,
    NombreCliente   NVARCHAR(200)   NOT NULL,
    Pais            NVARCHAR(100)   NOT NULL,
    Region          NVARCHAR(100)   NULL,
    Ciudad          NVARCHAR(100)   NULL,
    Cantidad        DECIMAL(12,4)   NOT NULL,
    PrecioUnitario  DECIMAL(12,2)   NOT NULL,
    DescuentoPct    DECIMAL(5,2)    NOT NULL DEFAULT 0,
    TotalFactura    DECIMAL(14,2)   NOT NULL,
    FechaVenta      DATETIME2       NOT NULL,
    FuenteOrigen    NVARCHAR(20)    NOT NULL,
    FechaCarga      DATETIME2       NOT NULL DEFAULT GETDATE(),
    CONSTRAINT PK_STG_VENTAS PRIMARY KEY (id_stg)
);
GO

CREATE INDEX idx_stg_factura  ON dbo.STG_VENTAS (NumeroFactura);
CREATE INDEX idx_stg_producto ON dbo.STG_VENTAS (CodigoProducto);
CREATE INDEX idx_stg_cliente  ON dbo.STG_VENTAS (CodigoCliente);
CREATE INDEX idx_stg_fuente   ON dbo.STG_VENTAS (FuenteOrigen);
GO
