USE [KRO_Training];
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
ALTER TABLE [AUDITORIA] ADD [descripcion] nvarchar(500) NOT NULL DEFAULT N'';

ALTER TABLE [AUDITORIA] ADD [modulo] nvarchar(100) NOT NULL DEFAULT N'';

ALTER TABLE [AUDITORIA] ADD [resultado] nvarchar(30) NOT NULL DEFAULT N'';

CREATE TABLE [ALERTA_DESERCION] (
    [alerta_id] int NOT NULL IDENTITY,
    [cliente_id] int NOT NULL,
    [prediccion_id] int NOT NULL,
    [nivel_riesgo] nvarchar(30) NOT NULL,
    [motivo] nvarchar(500) NOT NULL,
    [fecha_generacion] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [estado] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_ALERTA_DESERCION] PRIMARY KEY ([alerta_id]),
    CONSTRAINT [FK_ALERTA_DESERCION_CLIENTE] FOREIGN KEY ([cliente_id]) REFERENCES [CLIENTE] ([usuario_id]),
    CONSTRAINT [FK_ALERTA_DESERCION_PREDICCION] FOREIGN KEY ([prediccion_id]) REFERENCES [PREDICCION_DESERCION] ([prediccion_id])
);

CREATE TABLE [CONFIGURACION_GENERAL] (
    [configuracion_id] int NOT NULL IDENTITY,
    [nombre_gimnasio] nvarchar(150) NOT NULL,
    [telefono_contacto] nvarchar(30) NOT NULL,
    [correo_institucional] nvarchar(150) NOT NULL,
    [direccion] nvarchar(250) NOT NULL,
    [dias_inactividad_riesgo] int NOT NULL,
    [umbral_riesgo_alto] decimal(5,2) NOT NULL,
    [alertas_desercion_activas] bit NOT NULL,
    [mensaje_bienvenida] nvarchar(500) NOT NULL,
    [fecha_actualizacion] datetime2 NOT NULL DEFAULT ((sysdatetime())),
    [administrador_id] int NOT NULL,
    CONSTRAINT [PK_CONFIGURACION_GENERAL] PRIMARY KEY ([configuracion_id]),
    CONSTRAINT [FK_CONFIGURACION_GENERAL_ADMINISTRADOR] FOREIGN KEY ([administrador_id]) REFERENCES [ADMINISTRADOR] ([usuario_id])
);

CREATE INDEX [IX_ALERTA_DESERCION_CLIENTE_RIESGO_ESTADO] ON [ALERTA_DESERCION] ([cliente_id], [nivel_riesgo], [estado]);

CREATE INDEX [IX_ALERTA_DESERCION_FECHA] ON [ALERTA_DESERCION] ([fecha_generacion]);

CREATE INDEX [IX_ALERTA_DESERCION_prediccion_id] ON [ALERTA_DESERCION] ([prediccion_id]);

CREATE INDEX [IX_CONFIGURACION_GENERAL_administrador_id] ON [CONFIGURACION_GENERAL] ([administrador_id]);

CREATE UNIQUE INDEX [UQ_CONFIGURACION_GENERAL_UNICA] ON [CONFIGURACION_GENERAL] ([configuracion_id]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261203011652_AgregarAlertasAuditoriaYConfiguracionGeneral', N'10.0.12');

COMMIT;
GO

