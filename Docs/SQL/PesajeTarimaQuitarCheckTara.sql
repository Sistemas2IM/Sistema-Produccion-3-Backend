-- Pesaje: permitir tarimas con tara > 0 sin tipo de tara (idTipoTara NULL), por ejemplo tara manual.
-- La regla pesajeTarima_tara_CK exigía tara = 0 cuando idTipoTara es NULL.
-- Es idempotente. Ejecutar en DESARROLLO y en producción.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'pesajeTarima_tara_CK' AND parent_object_id = OBJECT_ID('dbo.pesajeTarima'))
    ALTER TABLE dbo.pesajeTarima DROP CONSTRAINT pesajeTarima_tara_CK;
GO
