-- Configuración del catálogo de flags (DESARROLLO y producción).
-- Es idempotente: se puede ejecutar varias veces. Busca las flags por codigo, no por idFlag.
-- Tipos de documento: 14 = Proceso OF (tablero de Máquinas), 15 = Tarjeta OF (Control de Pedidos).
-- Tablero: por ahora solo el 1 (HEIDELBERG SPEEDMASTER XL 105).

-- 1. Columna icono en catalogoFlag (ya existe en DESARROLLO)
IF COL_LENGTH('dbo.catalogoFlag', 'icono') IS NULL
    ALTER TABLE dbo.catalogoFlag ADD icono VARCHAR(90) NULL;
GO

-- 2. Íconos corregidos
UPDATE dbo.catalogoFlag SET icono = 'WarningAmberRounded' WHERE codigo = 'PROCESO_SUSPENDIDO';
UPDATE dbo.catalogoFlag SET icono = 'VerifiedOutlined'    WHERE codigo = 'RETENIDA_CALIDAD';
GO

-- 3. Flags manuales habilitadas en los tipos de documento y en el tablero
DECLARE @flags TABLE (codigo VARCHAR(30) NOT NULL, orden INT NOT NULL);
INSERT INTO @flags (codigo, orden) VALUES
    ('PROCESO_SUSPENDIDO',        1),
    ('RETENIDA_CALIDAD',          2),
    ('PENDIENTE_APROBACION_ARTE', 3),
    ('FALTA_MATERIAL',            5),
    ('CAMBIO_ESPECIFICACION',     6),
    ('URGENTE',                   7),
    ('REQUIERE_MUESTRA',          8);

DECLARE @tipos TABLE (tipoDocumento INT NOT NULL);
INSERT INTO @tipos (tipoDocumento) VALUES (14), (15);

DECLARE @tableros TABLE (idTablero INT NOT NULL);
INSERT INTO @tableros (idTablero) VALUES (1);

INSERT INTO dbo.flagTipoDocumento (idFlag, tipoDocumento, orden)
SELECT cf.idFlag, t.tipoDocumento, f.orden
FROM @flags f
JOIN dbo.catalogoFlag cf ON cf.codigo = f.codigo
CROSS JOIN @tipos t
WHERE NOT EXISTS (SELECT 1 FROM dbo.flagTipoDocumento x WHERE x.idFlag = cf.idFlag AND x.tipoDocumento = t.tipoDocumento);

INSERT INTO dbo.tableroFlag (idTablero, idFlag, orden)
SELECT tb.idTablero, cf.idFlag, f.orden
FROM @flags f
JOIN dbo.catalogoFlag cf ON cf.codigo = f.codigo
CROSS JOIN @tableros tb
WHERE NOT EXISTS (SELECT 1 FROM dbo.tableroFlag x WHERE x.idTablero = tb.idTablero AND x.idFlag = cf.idFlag);
GO
