/* ============================================================
   BASE DE DATOS: KRO TRAINING
   MOTOR: Microsoft SQL Server
   ============================================================ */


/* ============================================================
   1. CREAR BASE DE DATOS
   ============================================================ */

IF DB_ID('KRO_Training') IS NULL
BEGIN
    CREATE DATABASE KRO_Training;
END
GO

USE KRO_Training;
GO


/* ============================================================
   2. ELIMINAR TABLAS SI YA EXISTEN
      Se eliminan primero las tablas con dependencias.
   ============================================================ */

IF OBJECT_ID('dbo.VALIDACION_PREDICCION', 'U') IS NOT NULL DROP TABLE dbo.VALIDACION_PREDICCION;
IF OBJECT_ID('dbo.CALIFICACION_RECOMENDACION', 'U') IS NOT NULL DROP TABLE dbo.CALIFICACION_RECOMENDACION;
IF OBJECT_ID('dbo.PREDICCION_DESERCION', 'U') IS NOT NULL DROP TABLE dbo.PREDICCION_DESERCION;
IF OBJECT_ID('dbo.RECOMENDACION', 'U') IS NOT NULL DROP TABLE dbo.RECOMENDACION;
IF OBJECT_ID('dbo.INSCRIPCION_EVENTO', 'U') IS NOT NULL DROP TABLE dbo.INSCRIPCION_EVENTO;
IF OBJECT_ID('dbo.EVENTO', 'U') IS NOT NULL DROP TABLE dbo.EVENTO;
IF OBJECT_ID('dbo.PAGO', 'U') IS NOT NULL DROP TABLE dbo.PAGO;
IF OBJECT_ID('dbo.MEMBRESIA', 'U') IS NOT NULL DROP TABLE dbo.MEMBRESIA;
IF OBJECT_ID('dbo.PLAN_MEMBRESIA', 'U') IS NOT NULL DROP TABLE dbo.PLAN_MEMBRESIA;
IF OBJECT_ID('dbo.META', 'U') IS NOT NULL DROP TABLE dbo.META;
IF OBJECT_ID('dbo.EVALUACION_FISICA', 'U') IS NOT NULL DROP TABLE dbo.EVALUACION_FISICA;
IF OBJECT_ID('dbo.SESION_EJERCICIO', 'U') IS NOT NULL DROP TABLE dbo.SESION_EJERCICIO;
IF OBJECT_ID('dbo.SESION_ENTRENAMIENTO', 'U') IS NOT NULL DROP TABLE dbo.SESION_ENTRENAMIENTO;
IF OBJECT_ID('dbo.ASIGNACION_RUTINA', 'U') IS NOT NULL DROP TABLE dbo.ASIGNACION_RUTINA;
IF OBJECT_ID('dbo.RUTINA_EJERCICIO', 'U') IS NOT NULL DROP TABLE dbo.RUTINA_EJERCICIO;
IF OBJECT_ID('dbo.MULTIMEDIA_EJERCICIO', 'U') IS NOT NULL DROP TABLE dbo.MULTIMEDIA_EJERCICIO;
IF OBJECT_ID('dbo.EJERCICIO', 'U') IS NOT NULL DROP TABLE dbo.EJERCICIO;
IF OBJECT_ID('dbo.RUTINA', 'U') IS NOT NULL DROP TABLE dbo.RUTINA;
IF OBJECT_ID('dbo.OBSERVACION_ENTRENADOR', 'U') IS NOT NULL DROP TABLE dbo.OBSERVACION_ENTRENADOR;
IF OBJECT_ID('dbo.ASISTENCIA', 'U') IS NOT NULL DROP TABLE dbo.ASISTENCIA;
IF OBJECT_ID('dbo.HORARIO_TAREA', 'U') IS NOT NULL DROP TABLE dbo.HORARIO_TAREA;
IF OBJECT_ID('dbo.NOTIFICACION', 'U') IS NOT NULL DROP TABLE dbo.NOTIFICACION;
IF OBJECT_ID('dbo.AUDITORIA', 'U') IS NOT NULL DROP TABLE dbo.AUDITORIA;
IF OBJECT_ID('dbo.REPORTE', 'U') IS NOT NULL DROP TABLE dbo.REPORTE;
IF OBJECT_ID('dbo.PARAMETRO_RECOMENDACION', 'U') IS NOT NULL DROP TABLE dbo.PARAMETRO_RECOMENDACION;
IF OBJECT_ID('dbo.ADMINISTRADOR', 'U') IS NOT NULL DROP TABLE dbo.ADMINISTRADOR;
IF OBJECT_ID('dbo.ENTRENADOR', 'U') IS NOT NULL DROP TABLE dbo.ENTRENADOR;
IF OBJECT_ID('dbo.CLIENTE', 'U') IS NOT NULL DROP TABLE dbo.CLIENTE;
IF OBJECT_ID('dbo.ROL_PERMISO', 'U') IS NOT NULL DROP TABLE dbo.ROL_PERMISO;
IF OBJECT_ID('dbo.PERMISO', 'U') IS NOT NULL DROP TABLE dbo.PERMISO;
IF OBJECT_ID('dbo.ROL', 'U') IS NOT NULL DROP TABLE dbo.ROL;
IF OBJECT_ID('dbo.USUARIO', 'U') IS NOT NULL DROP TABLE dbo.USUARIO;
GO


/* ============================================================
   3. SEGURIDAD Y USUARIOS
   ============================================================ */

CREATE TABLE ROL
(
    rol_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(50) NOT NULL,

    CONSTRAINT PK_ROL
        PRIMARY KEY (rol_id),

    CONSTRAINT UQ_ROL_NOMBRE
        UNIQUE (nombre)
);
GO


CREATE TABLE PERMISO
(
    permiso_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(100) NOT NULL,
    descripcion NVARCHAR(255) NULL,

    CONSTRAINT PK_PERMISO
        PRIMARY KEY (permiso_id),

    CONSTRAINT UQ_PERMISO_NOMBRE
        UNIQUE (nombre)
);
GO


CREATE TABLE ROL_PERMISO
(
    rol_id INT NOT NULL,
    permiso_id INT NOT NULL,

    CONSTRAINT PK_ROL_PERMISO
        PRIMARY KEY (rol_id, permiso_id),

    CONSTRAINT FK_ROL_PERMISO_ROL
        FOREIGN KEY (rol_id)
        REFERENCES ROL(rol_id),

    CONSTRAINT FK_ROL_PERMISO_PERMISO
        FOREIGN KEY (permiso_id)
        REFERENCES PERMISO(permiso_id)
);
GO


CREATE TABLE USUARIO
(
    usuario_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(150) NOT NULL,
    correo NVARCHAR(150) NOT NULL,
    contrasena_hash NVARCHAR(255) NOT NULL,
    telefono NVARCHAR(30) NULL,
    foto_perfil NVARCHAR(500) NULL,
    estado NVARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_registro DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    rol_id INT NOT NULL,

    CONSTRAINT PK_USUARIO
        PRIMARY KEY (usuario_id),

    CONSTRAINT UQ_USUARIO_CORREO
        UNIQUE (correo),

    CONSTRAINT FK_USUARIO_ROL
        FOREIGN KEY (rol_id)
        REFERENCES ROL(rol_id),

    CONSTRAINT CK_USUARIO_ESTADO
        CHECK (estado IN ('ACTIVO', 'INACTIVO', 'BLOQUEADO'))
);
GO


CREATE TABLE CLIENTE
(
    usuario_id INT NOT NULL,
    badge_numero NVARCHAR(50) NULL, -- Número de carné o badge para control de asistencia
    objetivo NVARCHAR(100) NULL,
    nivel NVARCHAR(30) NULL,
    entrenador_id INT NULL,

    CONSTRAINT PK_CLIENTE
        PRIMARY KEY (usuario_id),

    CONSTRAINT UQ_CLIENTE_BADGE
        UNIQUE (badge_numero),

    CONSTRAINT FK_CLIENTE_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id),

    CONSTRAINT CK_CLIENTE_NIVEL
        CHECK (nivel IS NULL OR nivel IN
        ('PRINCIPIANTE', 'INTERMEDIO', 'AVANZADO'))
);
GO


CREATE TABLE ENTRENADOR
(
    usuario_id INT NOT NULL,
    especialidad NVARCHAR(150) NULL,

    CONSTRAINT PK_ENTRENADOR
        PRIMARY KEY (usuario_id),

    CONSTRAINT FK_ENTRENADOR_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id)
);
GO


/* FK CLIENTE -> ENTRENADOR */
ALTER TABLE CLIENTE
ADD CONSTRAINT FK_CLIENTE_ENTRENADOR
    FOREIGN KEY (entrenador_id)
    REFERENCES ENTRENADOR(usuario_id);
GO


CREATE TABLE ADMINISTRADOR
(
    usuario_id INT NOT NULL,

    CONSTRAINT PK_ADMINISTRADOR
        PRIMARY KEY (usuario_id),

    CONSTRAINT FK_ADMINISTRADOR_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id)
);
GO


/* ============================================================
   4. TAREAS, NOTIFICACIONES Y AUDITORÍA
   ============================================================ */

CREATE TABLE HORARIO_TAREA
(
    horario_id INT IDENTITY(1,1) NOT NULL,
    usuario_id INT NOT NULL,
    fecha DATE NOT NULL,
    tarea NVARCHAR(255) NOT NULL,
    estado NVARCHAR(30) NOT NULL DEFAULT 'PENDIENTE',

    CONSTRAINT PK_HORARIO_TAREA
        PRIMARY KEY (horario_id),

    CONSTRAINT FK_HORARIO_TAREA_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id)
);
GO


CREATE TABLE NOTIFICACION
(
    notificacion_id INT IDENTITY(1,1) NOT NULL,
    usuario_id INT NOT NULL,
    tipo NVARCHAR(50) NOT NULL,
    mensaje NVARCHAR(500) NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'NO_LEIDA',

    CONSTRAINT PK_NOTIFICACION
        PRIMARY KEY (notificacion_id),

    CONSTRAINT FK_NOTIFICACION_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id)
);
GO


CREATE TABLE AUDITORIA
(
    auditoria_id INT IDENTITY(1,1) NOT NULL,
    usuario_id INT NOT NULL,
    accion NVARCHAR(100) NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    detalle NVARCHAR(MAX) NULL,

    CONSTRAINT PK_AUDITORIA
        PRIMARY KEY (auditoria_id),

    CONSTRAINT FK_AUDITORIA_USUARIO
        FOREIGN KEY (usuario_id)
        REFERENCES USUARIO(usuario_id)
);
GO


CREATE TABLE REPORTE
(
    reporte_id INT IDENTITY(1,1) NOT NULL,
    tipo NVARCHAR(100) NOT NULL,
    periodo_inicio DATE NULL,
    periodo_fin DATE NULL,
    generado_por INT NOT NULL,
    fecha_generacion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    formato_exportado NVARCHAR(20) NULL,

    CONSTRAINT PK_REPORTE
        PRIMARY KEY (reporte_id),

    CONSTRAINT FK_REPORTE_USUARIO
        FOREIGN KEY (generado_por)
        REFERENCES USUARIO(usuario_id)
);
GO


/* ============================================================
   5. EJERCICIOS
   ============================================================ */

CREATE TABLE EJERCICIO
(
    ejercicio_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(150) NOT NULL,
    descripcion NVARCHAR(MAX) NULL,
    grupo_muscular NVARCHAR(100) NULL,

    CONSTRAINT PK_EJERCICIO
        PRIMARY KEY (ejercicio_id)
);
GO


CREATE TABLE MULTIMEDIA_EJERCICIO
(
    multimedia_id INT IDENTITY(1,1) NOT NULL,
    ejercicio_id INT NOT NULL,
    tipo NVARCHAR(30) NOT NULL,
    url NVARCHAR(500) NOT NULL,

    CONSTRAINT PK_MULTIMEDIA_EJERCICIO
        PRIMARY KEY (multimedia_id),

    CONSTRAINT FK_MULTIMEDIA_EJERCICIO
        FOREIGN KEY (ejercicio_id)
        REFERENCES EJERCICIO(ejercicio_id),

    CONSTRAINT CK_MULTIMEDIA_TIPO
        CHECK (tipo IN ('IMAGEN', 'VIDEO', 'GIF', 'OTRO'))
);
GO


/* ============================================================
   6. RUTINAS
   ============================================================ */

CREATE TABLE RUTINA
(
    rutina_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(150) NOT NULL,
    descripcion NVARCHAR(MAX) NULL,
    objetivo NVARCHAR(100) NULL,
    nivel NVARCHAR(30) NULL,
    entrenador_id INT NOT NULL,
    fecha_creacion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'ACTIVA',

    CONSTRAINT PK_RUTINA
        PRIMARY KEY (rutina_id),

    CONSTRAINT FK_RUTINA_ENTRENADOR
        FOREIGN KEY (entrenador_id)
        REFERENCES ENTRENADOR(usuario_id),

    CONSTRAINT CK_RUTINA_NIVEL
        CHECK (nivel IS NULL OR nivel IN
        ('PRINCIPIANTE', 'INTERMEDIO', 'AVANZADO'))
);
GO


CREATE TABLE RUTINA_EJERCICIO
(
    rutina_id INT NOT NULL,
    ejercicio_id INT NOT NULL,
    orden INT NOT NULL,
    series INT NOT NULL,
    repeticiones INT NOT NULL,
    descanso_segundos INT NOT NULL DEFAULT 60,

    CONSTRAINT PK_RUTINA_EJERCICIO
        PRIMARY KEY (rutina_id, ejercicio_id),

    CONSTRAINT FK_RUTINA_EJERCICIO_RUTINA
        FOREIGN KEY (rutina_id)
        REFERENCES RUTINA(rutina_id),

    CONSTRAINT FK_RUTINA_EJERCICIO_EJERCICIO
        FOREIGN KEY (ejercicio_id)
        REFERENCES EJERCICIO(ejercicio_id),

    CONSTRAINT UQ_RUTINA_EJERCICIO_ORDEN
        UNIQUE (rutina_id, orden),

    CONSTRAINT CK_RUTINA_EJERCICIO_SERIES
        CHECK (series > 0),

    CONSTRAINT CK_RUTINA_EJERCICIO_REPETICIONES
        CHECK (repeticiones > 0),

    CONSTRAINT CK_RUTINA_EJERCICIO_DESCANSO
        CHECK (descanso_segundos >= 0),

    CONSTRAINT CK_RUTINA_EJERCICIO_ORDEN_POSITIVO
        CHECK (orden > 0)
);
GO


/* ============================================================
   7. ASIGNACIÓN Y SESIONES
   ============================================================ */

CREATE TABLE ASIGNACION_RUTINA
(
    asignacion_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    rutina_id INT NOT NULL,
    entrenador_id INT NOT NULL,
    fecha_asignacion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'ACTIVA',

    CONSTRAINT PK_ASIGNACION_RUTINA
        PRIMARY KEY (asignacion_id),

    CONSTRAINT FK_ASIGNACION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT FK_ASIGNACION_RUTINA
        FOREIGN KEY (rutina_id)
        REFERENCES RUTINA(rutina_id),

    CONSTRAINT FK_ASIGNACION_ENTRENADOR
        FOREIGN KEY (entrenador_id)
        REFERENCES ENTRENADOR(usuario_id)
);
GO


CREATE TABLE SESION_ENTRENAMIENTO
(
    sesion_id INT IDENTITY(1,1) NOT NULL,
    asignacion_id INT NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'EN_PROGRESO',

    CONSTRAINT PK_SESION_ENTRENAMIENTO
        PRIMARY KEY (sesion_id),

    CONSTRAINT FK_SESION_ASIGNACION
        FOREIGN KEY (asignacion_id)
        REFERENCES ASIGNACION_RUTINA(asignacion_id)
);
GO


CREATE TABLE SESION_EJERCICIO
(
    sesion_id INT NOT NULL,
    ejercicio_id INT NOT NULL,
    series_completadas INT NULL,
    repeticiones_realizadas INT NULL,
    peso_utilizado DECIMAL(8,2) NULL,
    completado BIT NOT NULL DEFAULT 0,
    fecha_marcado DATETIME2 NULL,
    observaciones NVARCHAR(500) NULL,

    CONSTRAINT PK_SESION_EJERCICIO
        PRIMARY KEY (sesion_id, ejercicio_id),

    CONSTRAINT FK_SESION_EJERCICIO_SESION
        FOREIGN KEY (sesion_id)
        REFERENCES SESION_ENTRENAMIENTO(sesion_id),

    CONSTRAINT FK_SESION_EJERCICIO_EJERCICIO
        FOREIGN KEY (ejercicio_id)
        REFERENCES EJERCICIO(ejercicio_id),

    CONSTRAINT CK_SESION_SERIES
        CHECK (series_completadas IS NULL OR series_completadas >= 0),

    CONSTRAINT CK_SESION_REPETICIONES
        CHECK (repeticiones_realizadas IS NULL OR repeticiones_realizadas >= 0),

    CONSTRAINT CK_SESION_PESO
        CHECK (peso_utilizado IS NULL OR peso_utilizado >= 0)
);
GO


/* ============================================================
   8. EVALUACIONES FÍSICAS
   ============================================================ */

CREATE TABLE EVALUACION_FISICA
(
    evaluacion_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    entrenador_id INT NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    peso DECIMAL(6,2) NULL,
    estatura DECIMAL(5,2) NULL,
    medidas NVARCHAR(1000) NULL,
    observaciones NVARCHAR(MAX) NULL,
    tipo NVARCHAR(50) NULL,

    CONSTRAINT PK_EVALUACION_FISICA
        PRIMARY KEY (evaluacion_id),

    CONSTRAINT FK_EVALUACION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT FK_EVALUACION_ENTRENADOR
        FOREIGN KEY (entrenador_id)
        REFERENCES ENTRENADOR(usuario_id),

    CONSTRAINT CK_EVALUACION_PESO
        CHECK (peso IS NULL OR peso > 0),

    CONSTRAINT CK_EVALUACION_ESTATURA
        CHECK (estatura IS NULL OR estatura > 0)
);
GO


/* ============================================================
   9. METAS
   ============================================================ */

CREATE TABLE META
(
    meta_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    tipo NVARCHAR(100) NOT NULL,
    valor_objetivo DECIMAL(10,2) NULL,
    fecha_inicio DATE NOT NULL,
    fecha_limite DATE NULL,
    estado NVARCHAR(30) NOT NULL DEFAULT 'ACTIVA',

    CONSTRAINT PK_META
        PRIMARY KEY (meta_id),

    CONSTRAINT FK_META_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT CK_META_FECHAS
        CHECK (fecha_limite IS NULL OR fecha_limite >= fecha_inicio)
);
GO


/* ============================================================
   10. MEMBRESÍAS Y PAGOS
   ============================================================ */

CREATE TABLE PLAN_MEMBRESIA
(
    plan_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(100) NOT NULL,
    duracion_meses INT NOT NULL,
    precio DECIMAL(10,2) NOT NULL,

    CONSTRAINT PK_PLAN_MEMBRESIA
        PRIMARY KEY (plan_id),

    CONSTRAINT CK_PLAN_DURACION
        CHECK (duracion_meses > 0),

    CONSTRAINT CK_PLAN_PRECIO
        CHECK (precio >= 0)
);
GO


CREATE TABLE MEMBRESIA
(
    membresia_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    plan_id INT NOT NULL,
    fecha_inicio DATE NOT NULL,
    fecha_fin DATE NOT NULL,
    estado NVARCHAR(30) NOT NULL DEFAULT 'ACTIVA',

    CONSTRAINT PK_MEMBRESIA
        PRIMARY KEY (membresia_id),

    CONSTRAINT FK_MEMBRESIA_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT FK_MEMBRESIA_PLAN
        FOREIGN KEY (plan_id)
        REFERENCES PLAN_MEMBRESIA(plan_id),

    CONSTRAINT CK_MEMBRESIA_FECHAS
        CHECK (fecha_fin >= fecha_inicio)
);
GO


CREATE TABLE PAGO
(
    pago_id INT IDENTITY(1,1) NOT NULL,
    membresia_id INT NOT NULL,
    monto DECIMAL(10,2) NOT NULL,
    fecha_pago DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    metodo_pago NVARCHAR(30) NOT NULL,
    registrado_por INT NOT NULL,

    CONSTRAINT PK_PAGO
        PRIMARY KEY (pago_id),

    CONSTRAINT FK_PAGO_MEMBRESIA
        FOREIGN KEY (membresia_id)
        REFERENCES MEMBRESIA(membresia_id),

    CONSTRAINT FK_PAGO_USUARIO
        FOREIGN KEY (registrado_por)
        REFERENCES USUARIO(usuario_id),

    CONSTRAINT CK_PAGO_MONTO
        CHECK (monto > 0),

    CONSTRAINT CK_PAGO_METODO
        CHECK (metodo_pago IN
        ('EFECTIVO', 'TARJETA', 'SINPE', 'TRANSFERENCIA', 'OTRO'))
);
GO


/* ============================================================
   11. ASISTENCIA
   ============================================================ */

CREATE TABLE ASISTENCIA
(
    asistencia_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    fecha DATE NOT NULL,
    hora TIME NOT NULL,

    CONSTRAINT PK_ASISTENCIA
        PRIMARY KEY (asistencia_id),

    CONSTRAINT FK_ASISTENCIA_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT UQ_ASISTENCIA_CLIENTE_FECHA
        UNIQUE (cliente_id, fecha)
);
GO


/* ============================================================
   12. EVENTOS
   ============================================================ */

CREATE TABLE EVENTO
(
    evento_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(150) NOT NULL,
    descripcion NVARCHAR(MAX) NULL,
    fecha DATETIME2 NOT NULL,
    cupo_maximo INT NOT NULL,
    estado NVARCHAR(30) NOT NULL DEFAULT 'ACTIVO',
    administrador_id INT NOT NULL,

    CONSTRAINT PK_EVENTO
        PRIMARY KEY (evento_id),

    CONSTRAINT FK_EVENTO_ADMINISTRADOR
        FOREIGN KEY (administrador_id)
        REFERENCES ADMINISTRADOR(usuario_id),

    CONSTRAINT CK_EVENTO_CUPO
        CHECK (cupo_maximo > 0)
);
GO


CREATE TABLE INSCRIPCION_EVENTO
(
    evento_id INT NOT NULL,
    cliente_id INT NOT NULL,
    fecha_inscripcion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'INSCRITO',

    CONSTRAINT PK_INSCRIPCION_EVENTO
        PRIMARY KEY (evento_id, cliente_id),

    CONSTRAINT FK_INSCRIPCION_EVENTO
        FOREIGN KEY (evento_id)
        REFERENCES EVENTO(evento_id),

    CONSTRAINT FK_INSCRIPCION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id)
);
GO


/* ============================================================
   13. RECOMENDACIONES
   ============================================================ */

CREATE TABLE RECOMENDACION
(
    recomendacion_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    rutina_sugerida_id INT NOT NULL,
    entrenador_id INT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    estado NVARCHAR(30) NOT NULL DEFAULT 'PENDIENTE',

    CONSTRAINT PK_RECOMENDACION
        PRIMARY KEY (recomendacion_id),

    CONSTRAINT FK_RECOMENDACION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT FK_RECOMENDACION_RUTINA
        FOREIGN KEY (rutina_sugerida_id)
        REFERENCES RUTINA(rutina_id),

    CONSTRAINT FK_RECOMENDACION_ENTRENADOR
        FOREIGN KEY (entrenador_id)
        REFERENCES ENTRENADOR(usuario_id)
);
GO


CREATE TABLE CALIFICACION_RECOMENDACION
(
    calificacion_id INT IDENTITY(1,1) NOT NULL,
    recomendacion_id INT NOT NULL,
    cliente_id INT NOT NULL,
    valor INT NOT NULL,
    comentario NVARCHAR(500) NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CONSTRAINT PK_CALIFICACION_RECOMENDACION
        PRIMARY KEY (calificacion_id),

    CONSTRAINT FK_CALIFICACION_RECOMENDACION
        FOREIGN KEY (recomendacion_id)
        REFERENCES RECOMENDACION(recomendacion_id),

    CONSTRAINT FK_CALIFICACION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT UQ_CALIFICACION_RECOMENDACION
        UNIQUE (recomendacion_id),

    CONSTRAINT CK_CALIFICACION_VALOR
        CHECK (valor BETWEEN 1 AND 5)
);
GO


CREATE TABLE PARAMETRO_RECOMENDACION
(
    parametro_id INT IDENTITY(1,1) NOT NULL,
    nombre NVARCHAR(100) NOT NULL,
    valor NVARCHAR(500) NOT NULL,
    administrador_id INT NOT NULL,

    CONSTRAINT PK_PARAMETRO_RECOMENDACION
        PRIMARY KEY (parametro_id),

    CONSTRAINT FK_PARAMETRO_ADMINISTRADOR
        FOREIGN KEY (administrador_id)
        REFERENCES ADMINISTRADOR(usuario_id)
);
GO


/* ============================================================
   14. PREDICCIÓN DE DESERCIÓN
   ============================================================ */

CREATE TABLE PREDICCION_DESERCION
(
    prediccion_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    nivel_riesgo NVARCHAR(30) NOT NULL,
    confiabilidad DECIMAL(5,2) NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CONSTRAINT PK_PREDICCION_DESERCION
        PRIMARY KEY (prediccion_id),

    CONSTRAINT FK_PREDICCION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT CK_PREDICCION_RIESGO
        CHECK (nivel_riesgo IN ('BAJO', 'MEDIO', 'ALTO')),

    CONSTRAINT CK_PREDICCION_CONFIABILIDAD
        CHECK (confiabilidad BETWEEN 0 AND 100)
);
GO


CREATE TABLE VALIDACION_PREDICCION
(
    validacion_id INT IDENTITY(1,1) NOT NULL,
    prediccion_id INT NOT NULL,
    administrador_id INT NOT NULL,
    resultado NVARCHAR(50) NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CONSTRAINT PK_VALIDACION_PREDICCION
        PRIMARY KEY (validacion_id),

    CONSTRAINT FK_VALIDACION_PREDICCION
        FOREIGN KEY (prediccion_id)
        REFERENCES PREDICCION_DESERCION(prediccion_id),

    CONSTRAINT FK_VALIDACION_ADMINISTRADOR
        FOREIGN KEY (administrador_id)
        REFERENCES ADMINISTRADOR(usuario_id),

    CONSTRAINT UQ_VALIDACION_PREDICCION
        UNIQUE (prediccion_id)
);
GO


/* ============================================================
   15. OBSERVACIONES DEL ENTRENADOR
   ============================================================ */

CREATE TABLE OBSERVACION_ENTRENADOR
(
    observacion_id INT IDENTITY(1,1) NOT NULL,
    cliente_id INT NOT NULL,
    entrenador_id INT NOT NULL,
    fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    contenido NVARCHAR(MAX) NOT NULL,

    CONSTRAINT PK_OBSERVACION_ENTRENADOR
        PRIMARY KEY (observacion_id),

    CONSTRAINT FK_OBSERVACION_CLIENTE
        FOREIGN KEY (cliente_id)
        REFERENCES CLIENTE(usuario_id),

    CONSTRAINT FK_OBSERVACION_ENTRENADOR
        FOREIGN KEY (entrenador_id)
        REFERENCES ENTRENADOR(usuario_id)
);
GO


/* ============================================================
   16. ÍNDICES
   ============================================================ */

CREATE INDEX IX_USUARIO_ROL
ON USUARIO(rol_id);
GO

CREATE INDEX IX_CLIENTE_ENTRENADOR
ON CLIENTE(entrenador_id);
GO

CREATE INDEX IX_CLIENTE_BADGE
ON CLIENTE(badge_numero);
GO

CREATE INDEX IX_RUTINA_ENTRENADOR
ON RUTINA(entrenador_id);
GO

CREATE INDEX IX_ASIGNACION_CLIENTE
ON ASIGNACION_RUTINA(cliente_id);
GO

CREATE INDEX IX_ASIGNACION_ENTRENADOR
ON ASIGNACION_RUTINA(entrenador_id);
GO

CREATE INDEX IX_SESION_ASIGNACION
ON SESION_ENTRENAMIENTO(asignacion_id);
GO

CREATE INDEX IX_EVALUACION_CLIENTE
ON EVALUACION_FISICA(cliente_id);
GO

CREATE INDEX IX_MEMBRESIA_CLIENTE
ON MEMBRESIA(cliente_id);
GO

CREATE INDEX IX_PAGO_MEMBRESIA
ON PAGO(membresia_id);
GO

CREATE INDEX IX_ASISTENCIA_CLIENTE_FECHA
ON ASISTENCIA(cliente_id, fecha);
GO

CREATE INDEX IX_RECOMENDACION_CLIENTE
ON RECOMENDACION(cliente_id);
GO

CREATE INDEX IX_PREDICCION_CLIENTE
ON PREDICCION_DESERCION(cliente_id);
GO

CREATE INDEX IX_NOTIFICACION_USUARIO
ON NOTIFICACION(usuario_id);
GO

CREATE INDEX IX_AUDITORIA_USUARIO_FECHA
ON AUDITORIA(usuario_id, fecha);
GO


/* ============================================================
   17. DATOS INICIALES DE ROLES
   ============================================================ */

INSERT INTO ROL (nombre)
VALUES
    ('ADMINISTRADOR'),
    ('ENTRENADOR'),
    ('CLIENTE');
GO


/* ============================================================
   FIN DEL SCRIPT
   ============================================================ */


   ALTER TABLE USUARIO ADD cedula NVARCHAR(20) NULL;


   -- ============================================================
-- Correr esto, no borra nada, solo agrega si falta algo
-- ============================================================

USE KRO_Training;
GO

-- PASO 1: Tabla VISITANTE
IF OBJECT_ID('dbo.VISITANTE', 'U') IS NULL
BEGIN
    CREATE TABLE VISITANTE
    (
        visitante_id       INT IDENTITY(1,1) NOT NULL,
        nombre             NVARCHAR(150) NOT NULL,
        correo             NVARCHAR(150) NOT NULL,
        telefono           NVARCHAR(30) NULL,
        fecha_registro     DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        convertido_cliente BIT NOT NULL DEFAULT 0,
        usuario_id         INT NULL,

        CONSTRAINT PK_VISITANTE PRIMARY KEY (visitante_id),
        CONSTRAINT UQ_VISITANTE_CORREO UNIQUE (correo),
        CONSTRAINT FK_VISITANTE_USUARIO FOREIGN KEY (usuario_id) REFERENCES USUARIO(usuario_id)
    );
END
GO

-- PASO 2: Corregir clientes con badge_numero en NULL
UPDATE CLIENTE
SET badge_numero = 'CLI-' + RIGHT('00000' + CAST(usuario_id AS VARCHAR), 5)
WHERE badge_numero IS NULL;
GO

-- PASO 3: Usuarios de prueba
IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE correo = 'admin@kro.com')
BEGIN
    INSERT INTO USUARIO (nombre, correo, contrasena_hash, rol_id, estado)
    VALUES ('Admin Prueba', 'admin@kro.com', '1234', 1, 'ACTIVO');

    INSERT INTO ADMINISTRADOR (usuario_id)
    VALUES ((SELECT usuario_id FROM USUARIO WHERE correo = 'admin@kro.com'));
END
GO

IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE correo = 'entrenador@kro.com')
BEGIN
    INSERT INTO USUARIO (nombre, correo, contrasena_hash, rol_id, estado)
    VALUES ('Entrenador Prueba', 'entrenador@kro.com', '1234', 2, 'ACTIVO');

    INSERT INTO ENTRENADOR (usuario_id)
    VALUES ((SELECT usuario_id FROM USUARIO WHERE correo = 'entrenador@kro.com'));
END
GO

IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE correo = 'cliente@kro.com')
BEGIN
    INSERT INTO USUARIO (nombre, correo, contrasena_hash, rol_id, estado)
    VALUES ('Cliente Prueba', 'cliente@kro.com', '1234', 3, 'ACTIVO');

    INSERT INTO CLIENTE (usuario_id, badge_numero)
    VALUES (
        (SELECT usuario_id FROM USUARIO WHERE correo = 'cliente@kro.com'),
        'CLI-' + RIGHT('00000' + CAST((SELECT usuario_id FROM USUARIO WHERE correo = 'cliente@kro.com') AS VARCHAR), 5)
    );
END
GO

-- PASO 4: Plan y membresía activa para el cliente de prueba
IF NOT EXISTS (SELECT 1 FROM PLAN_MEMBRESIA WHERE nombre = 'Mensual')
BEGIN
    INSERT INTO PLAN_MEMBRESIA (nombre, duracion_meses, precio)
    VALUES ('Mensual', 1, 20000);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM MEMBRESIA
    WHERE cliente_id = (SELECT usuario_id FROM USUARIO WHERE correo = 'cliente@kro.com')
)
BEGIN
    INSERT INTO MEMBRESIA (cliente_id, plan_id, fecha_inicio, fecha_fin, estado)
    VALUES (
        (SELECT usuario_id FROM USUARIO WHERE correo = 'cliente@kro.com'),
        (SELECT plan_id FROM PLAN_MEMBRESIA WHERE nombre = 'Mensual'),
        GETDATE(),
        DATEADD(MONTH, 1, GETDATE()),
        'ACTIVA'
    );
END
GO

-- PASO 5: Asignar el cliente de prueba al entrenador de prueba
UPDATE CLIENTE
SET entrenador_id = (SELECT usuario_id FROM USUARIO WHERE correo = 'entrenador@kro.com')
WHERE usuario_id = (SELECT usuario_id FROM USUARIO WHERE correo = 'cliente@kro.com');
GO

PRINT 'Script completado.';
GO


/* ============================================================
   FIN DEL SCRIPT para el sprint1
   ============================================================ */

   /* ============================================================
   ACTUALIZACION HU-66 / SCRUM-63
   OBJETIVO: Agregar el catalogo inicial de permisos.

   Ejecutar UNICAMENTE este bloque completo.
   Requiere las tablas existentes de KRO_Training.
   No elimina datos ni asigna permisos a los roles.
   Puede repetirse: agrega solamente los nombres que falten.
   ============================================================ */

USE [KRO_Training];
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.PERMISO (nombre, descripcion)
    SELECT propuesta.nombre, propuesta.descripcion
    FROM
    (
        VALUES
        (N'COLABORADORES_VER',
         N'Consultar el listado de colaboradores.'),

        (N'COLABORADORES_CREAR',
         N'Registrar nuevos colaboradores.'),

        (N'COLABORADORES_EDITAR',
         N'Editar la información y el rol de colaboradores.'),

        (N'COLABORADORES_BAJA',
         N'Dar de baja a colaboradores.'),

        (N'USUARIOS_VER',
         N'Consultar el listado de usuarios.'),

        (N'USUARIOS_ASIGNAR_ROL',
         N'Asignar un rol a un usuario.'),

        (N'ROLES_VER',
         N'Consultar los roles y sus permisos.'),

        (N'ROLES_CONFIGURAR',
         N'Configurar los permisos asociados a un rol.'),

        (N'PANEL_VER',
         N'Acceder al panel principal.')
    ) AS propuesta(nombre, descripcion)
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.PERMISO AS existente
        WHERE existente.nombre = propuesta.nombre
    );

    COMMIT TRANSACTION;

    PRINT N'HU-66: catálogo de permisos actualizado.';

    SELECT permiso_id, nombre, descripcion
    FROM dbo.PERMISO
    ORDER BY nombre;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

/* ================= FIN ACTUALIZACION HU-66 ================= */

/* ======================SPRINT 2======================================
   ACTUALIZACIÓN: Campos de salud y actividad de asistencia
   Fecha: 2026-10-21

   Compatible con los campos definidos en las migraciones:
   AgregarCamposSaludCliente
   AgregarTipoActividadAsistencia

   Ejecutar únicamente este bloque.
   Conserva los registros existentes.
   Agrega cada columna solamente si falta.
   ============================================================ */

USE [KRO_Training];
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.CLIENTE', N'U') IS NULL
       OR OBJECT_ID(N'dbo.ASISTENCIA', N'U') IS NULL
    BEGIN
        THROW 50001,
            'No se encontraron las tablas CLIENTE y ASISTENCIA. Revise la base seleccionada.',
            1;
    END;

    IF COL_LENGTH(N'dbo.CLIENTE', N'Alergias') IS NULL
    BEGIN
        ALTER TABLE dbo.CLIENTE
        ADD Alergias NVARCHAR(MAX) NULL;
    END;

    IF COL_LENGTH(N'dbo.CLIENTE', N'ContactoEmergencia') IS NULL
    BEGIN
        ALTER TABLE dbo.CLIENTE
        ADD ContactoEmergencia NVARCHAR(MAX) NULL;
    END;

    IF COL_LENGTH(N'dbo.CLIENTE', N'Medicamentos') IS NULL
    BEGIN
        ALTER TABLE dbo.CLIENTE
        ADD Medicamentos NVARCHAR(MAX) NULL;
    END;

    IF COL_LENGTH(N'dbo.CLIENTE', N'Padecimientos') IS NULL
    BEGIN
        ALTER TABLE dbo.CLIENTE
        ADD Padecimientos NVARCHAR(MAX) NULL;
    END;

    IF COL_LENGTH(N'dbo.ASISTENCIA', N'TipoActividad') IS NULL
    BEGIN
        ALTER TABLE dbo.ASISTENCIA
        ADD TipoActividad NVARCHAR(MAX) NULL;
    END;

    COMMIT TRANSACTION;

    PRINT 'Actualización completada correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

/* =========================Sprint 2===================================
   ACTUALIZACION: Tipo y nivel de los ejercicios
   Fecha: 2026-10-21
   Equivalente a los campos de AgregarTipoYNivelEjercicio.

   Ejecutar solamente este bloque.
   Conserva los datos y agrega las columnas si faltan.
   ============================================================ */

USE [KRO_Training];
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.EJERCICIO', N'U') IS NULL
    BEGIN
        THROW 50001,
            'No existe la tabla EJERCICIO. Revise la base seleccionada.',
            1;
    END;

    IF COL_LENGTH(N'dbo.EJERCICIO', N'Nivel') IS NULL
    BEGIN
        ALTER TABLE dbo.EJERCICIO
        ADD Nivel NVARCHAR(MAX) NULL;
    END;

    IF COL_LENGTH(N'dbo.EJERCICIO', N'Tipo') IS NULL
    BEGIN
        ALTER TABLE dbo.EJERCICIO
        ADD Tipo NVARCHAR(MAX) NULL;
    END;

    COMMIT TRANSACTION;

    PRINT 'Columnas Nivel y Tipo verificadas correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

/* =========================Sprint 2===================================
Historia de Usuario 1,2 y 3*/

USE KRO_Training;
GO

IF COL_LENGTH('dbo.SESION_EJERCICIO', 'series_asignadas') IS NULL
    ALTER TABLE dbo.SESION_EJERCICIO
    ADD series_asignadas INT NULL;
GO

IF COL_LENGTH('dbo.SESION_EJERCICIO', 'repeticiones_asignadas') IS NULL
    ALTER TABLE dbo.SESION_EJERCICIO
    ADD repeticiones_asignadas INT NULL;
GO

IF COL_LENGTH('dbo.SESION_EJERCICIO', 'descanso_segundos_asignado') IS NULL
    ALTER TABLE dbo.SESION_EJERCICIO
    ADD descanso_segundos_asignado INT NULL;
GO


/* ===================== SPRINT 3 =======================================
   KRÒ Training - Rol EMPLEADO y horario del personal
   Ejecutar una sola vez sobre la base KRO_Training.
   Los usuarios se crean desde la página (Gestión de personal).
   ============================================================ */

USE KRO_Training;
GO

/* 1. Rol EMPLEADO */
IF NOT EXISTS (SELECT 1 FROM ROL WHERE nombre = 'EMPLEADO')
BEGIN
    INSERT INTO ROL (nombre) VALUES ('EMPLEADO');
END
GO

/* 2. Tabla EMPLEADO (extensión de USUARIO, igual que ENTRENADOR y ADMINISTRADOR) */
IF OBJECT_ID('dbo.EMPLEADO', 'U') IS NULL
BEGIN
    CREATE TABLE EMPLEADO
    (
        usuario_id INT NOT NULL,

        CONSTRAINT PK_EMPLEADO
            PRIMARY KEY (usuario_id),

        CONSTRAINT FK_EMPLEADO_USUARIO
            FOREIGN KEY (usuario_id)
            REFERENCES USUARIO(usuario_id)
    );
END
GO

/* 3. Horario semanal del personal (una fila por persona y día).
      dia_semana: 1 = Lunes ... 7 = Domingo
      turno: texto libre de la celda, por ejemplo "07:00-13:00" o "Descanso" */
IF OBJECT_ID('dbo.HORARIO_PERSONAL', 'U') IS NULL
BEGIN
    CREATE TABLE HORARIO_PERSONAL
    (
        usuario_id INT NOT NULL,
        dia_semana TINYINT NOT NULL,
        turno NVARCHAR(100) NULL,

        CONSTRAINT PK_HORARIO_PERSONAL
            PRIMARY KEY (usuario_id, dia_semana),

        CONSTRAINT FK_HORARIO_PERSONAL_USUARIO
            FOREIGN KEY (usuario_id)
            REFERENCES USUARIO(usuario_id),

        CONSTRAINT CK_HORARIO_PERSONAL_DIA
            CHECK (dia_semana BETWEEN 1 AND 7)
    );
END
GO

/* ============================================================
   CAMBIOS: Ficha medica para personal (no clientes)
   Los clientes siguen usando las columnas de CLIENTE.
   Idempotente.
   ============================================================ */

IF OBJECT_ID('dbo.FICHA_MEDICA', 'U') IS NULL
BEGIN
    CREATE TABLE FICHA_MEDICA
    (
        usuario_id INT NOT NULL,
        contacto_emergencia NVARCHAR(200) NULL,
        alergias NVARCHAR(MAX) NULL,
        padecimientos NVARCHAR(MAX) NULL,
        medicamentos NVARCHAR(MAX) NULL,

        CONSTRAINT PK_FICHA_MEDICA
            PRIMARY KEY (usuario_id),

        CONSTRAINT FK_FICHA_MEDICA_USUARIO
            FOREIGN KEY (usuario_id)
            REFERENCES USUARIO(usuario_id)
    );
END
GO

-- Fecha: 12/11/2026
-- Sprint: 3
-- HU-17: Registrar medidas corporales (Cliente)
-- Crea la tabla MEDIDA_CORPORAL para guardar peso, estatura,
-- cintura, cadera y brazo del cliente, junto con la fecha del registro.

USE [KRO_Training];
GO

IF OBJECT_ID(N'dbo.MEDIDA_CORPORAL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MEDIDA_CORPORAL
    (
        medida_id INT IDENTITY(1,1) NOT NULL,
        cliente_id INT NOT NULL,
        fecha DATETIME2 NOT NULL,
        peso DECIMAL(5,2) NOT NULL,
        estatura DECIMAL(3,2) NOT NULL,
        cintura DECIMAL(5,2) NULL,
        cadera DECIMAL(5,2) NULL,
        brazo DECIMAL(5,2) NULL,

        CONSTRAINT PK_MEDIDA_CORPORAL
            PRIMARY KEY (medida_id),

        CONSTRAINT FK_MEDIDA_CORPORAL_CLIENTE
            FOREIGN KEY (cliente_id)
            REFERENCES dbo.CLIENTE(usuario_id),

        CONSTRAINT CK_MEDIDA_CORPORAL_PESO
            CHECK (peso BETWEEN 1 AND 700),

        CONSTRAINT CK_MEDIDA_CORPORAL_ESTATURA
            CHECK (estatura BETWEEN 0.30 AND 3.00),

        CONSTRAINT CK_MEDIDA_CORPORAL_CINTURA
            CHECK (cintura IS NULL OR cintura BETWEEN 1 AND 300),

        CONSTRAINT CK_MEDIDA_CORPORAL_CADERA
            CHECK (cadera IS NULL OR cadera BETWEEN 1 AND 300),

        CONSTRAINT CK_MEDIDA_CORPORAL_BRAZO
            CHECK (brazo IS NULL OR brazo BETWEEN 1 AND 150)
    );

    CREATE INDEX IX_MEDIDA_CORPORAL_CLIENTE_FECHA
        ON dbo.MEDIDA_CORPORAL (cliente_id, fecha);

    PRINT N'Tabla MEDIDA_CORPORAL creada correctamente.';
END
ELSE
BEGIN
    PRINT N'La tabla MEDIDA_CORPORAL ya existe. No se realizaron cambios.';
END;
GO

/* ============================================================
   Usuario de prueba EMPLEADO (empleado@kro.com / 12345)
   Requiere el rol EMPLEADO y la tabla EMPLEADO (Sprint 3).
   ============================================================ */

IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE correo = 'empleado@kro.com')
BEGIN
    INSERT INTO USUARIO (nombre, correo, contrasena_hash, rol_id, estado)
    VALUES ('Empleado Prueba', 'empleado@kro.com', '12345',
            (SELECT rol_id FROM ROL WHERE nombre = 'EMPLEADO'), 'ACTIVO');

    INSERT INTO EMPLEADO (usuario_id)
    VALUES ((SELECT usuario_id FROM USUARIO WHERE correo = 'empleado@kro.com'));
END
GO

/* ============================================================
   Repartir clientes entre entrenadores (equilibrado)
   Ejecutar UNICAMENTE este bloque. Se puede repetir sin problema.
   ============================================================ */

USE KRO_Training;
GO

DECLARE @Ent TABLE (id INT PRIMARY KEY);
INSERT INTO @Ent (id)
SELECT e.usuario_id
FROM ENTRENADOR e
JOIN USUARIO u ON u.usuario_id = e.usuario_id
JOIN ROL r ON r.rol_id = u.rol_id
WHERE UPPER(u.estado) = 'ACTIVO' AND r.nombre = 'ENTRENADOR';

DECLARE @Cli TABLE (id INT PRIMARY KEY);
INSERT INTO @Cli (id)
SELECT c.usuario_id
FROM CLIENTE c
JOIN USUARIO u ON u.usuario_id = c.usuario_id
JOIN ROL r ON r.rol_id = u.rol_id
WHERE UPPER(u.estado) = 'ACTIVO' AND r.nombre = 'CLIENTE';

DECLARE @cliente INT, @destino INT, @origen INT, @maximo INT, @minimo INT, @movidos INT = 0;

IF NOT EXISTS (SELECT 1 FROM @Ent)
BEGIN
    PRINT 'No hay entrenadores activos; no se hizo ningun cambio.';
END
ELSE
BEGIN
    /* 1. Clientes sin entrenador valido -> al entrenador con menos clientes */
    WHILE EXISTS (SELECT 1 FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id
                  WHERE c.entrenador_id IS NULL OR c.entrenador_id NOT IN (SELECT id FROM @Ent))
    BEGIN
        SELECT TOP 1 @cliente = c.usuario_id
        FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id
        WHERE c.entrenador_id IS NULL OR c.entrenador_id NOT IN (SELECT id FROM @Ent)
        ORDER BY c.usuario_id;

        SELECT TOP 1 @destino = t.id
        FROM @Ent t
        ORDER BY (SELECT COUNT(*) FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id
                  WHERE c.entrenador_id = t.id), t.id;

        UPDATE CLIENTE SET entrenador_id = @destino WHERE usuario_id = @cliente;
        SET @movidos += 1;
    END

    /* 2. Equilibrar: del que tiene mas al que tiene menos, hasta que la diferencia sea <= 1 */
    WHILE 1 = 1
    BEGIN
        SELECT TOP 1 @origen = t.id,
               @maximo = (SELECT COUNT(*) FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id WHERE c.entrenador_id = t.id)
        FROM @Ent t
        ORDER BY (SELECT COUNT(*) FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id WHERE c.entrenador_id = t.id) DESC, t.id;

        SELECT TOP 1 @destino = t.id,
               @minimo = (SELECT COUNT(*) FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id WHERE c.entrenador_id = t.id)
        FROM @Ent t
        ORDER BY (SELECT COUNT(*) FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id WHERE c.entrenador_id = t.id), t.id;

        IF @maximo - @minimo <= 1 BREAK;

        SELECT TOP 1 @cliente = c.usuario_id
        FROM CLIENTE c JOIN @Cli x ON x.id = c.usuario_id
        WHERE c.entrenador_id = @origen
        ORDER BY c.usuario_id DESC;

        UPDATE CLIENTE SET entrenador_id = @destino WHERE usuario_id = @cliente;
        SET @movidos += 1;
    END

    PRINT 'Clientes reasignados: ' + CAST(@movidos AS varchar(10));
END
GO

/* ============================================================
   Membresia de bienvenida para clientes sin membresia
   Se puede repetir sin problema.
   ============================================================ */

USE KRO_Training;
GO

DECLARE @plan INT, @creadas INT = 0;

SELECT TOP 1 @plan = plan_id
FROM PLAN_MEMBRESIA
ORDER BY CASE WHEN duracion_meses = 1 THEN 0 ELSE 1 END, duracion_meses, plan_id;

IF @plan IS NULL
BEGIN
    PRINT 'No hay planes de membresia; no se creo ninguna.';
END
ELSE
BEGIN
    INSERT INTO MEMBRESIA (cliente_id, plan_id, fecha_inicio, fecha_fin, estado)
    SELECT c.usuario_id, @plan, CAST(GETDATE() AS date), DATEADD(MONTH, 1, CAST(GETDATE() AS date)), 'ACTIVA'
    FROM CLIENTE c
    JOIN USUARIO u ON u.usuario_id = c.usuario_id
    JOIN ROL r ON r.rol_id = u.rol_id
    WHERE r.nombre = 'CLIENTE'
      AND UPPER(u.estado) = 'ACTIVO'
      AND NOT EXISTS (SELECT 1 FROM MEMBRESIA m WHERE m.cliente_id = c.usuario_id);

    SET @creadas = @@ROWCOUNT;
    PRINT 'Membresias de bienvenida creadas: ' + CAST(@creadas AS varchar(10));
END
GO

/* ==========================================================================
   Cambios se puede ejecutar varias veces.
   Seleccionar TODO este bloque (desde este comentario hasta el ultimo GO) y
   ejecutarlo en SSMS sobre la base KRO_Training.
   ========================================================================== */

-- 1. AUDITORIA: columnas usadas por el registro de auditoria y su reporte PDF
IF COL_LENGTH('dbo.AUDITORIA', 'descripcion') IS NULL
    ALTER TABLE dbo.AUDITORIA ADD descripcion NVARCHAR(500) NOT NULL
        CONSTRAINT DF_AUDITORIA_descripcion DEFAULT N'';
GO
IF COL_LENGTH('dbo.AUDITORIA', 'modulo') IS NULL
    ALTER TABLE dbo.AUDITORIA ADD modulo NVARCHAR(100) NOT NULL
        CONSTRAINT DF_AUDITORIA_modulo DEFAULT N'';
GO
IF COL_LENGTH('dbo.AUDITORIA', 'resultado') IS NULL
    ALTER TABLE dbo.AUDITORIA ADD resultado NVARCHAR(30) NOT NULL
        CONSTRAINT DF_AUDITORIA_resultado DEFAULT N'';
GO

-- 2. ALERTA_DESERCION (alertas de desercion, sincronizadas con el reporte de riesgo)
IF OBJECT_ID(N'dbo.ALERTA_DESERCION', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ALERTA_DESERCION
    (
        alerta_id         INT IDENTITY(1,1) NOT NULL,
        cliente_id        INT NOT NULL,
        prediccion_id     INT NOT NULL,
        nivel_riesgo      NVARCHAR(30)  NOT NULL,
        motivo            NVARCHAR(500) NOT NULL,
        fecha_generacion  DATETIME2 NOT NULL CONSTRAINT DF_ALERTA_DESERCION_fecha DEFAULT (SYSDATETIME()),
        estado            NVARCHAR(30)  NOT NULL,
        CONSTRAINT PK_ALERTA_DESERCION PRIMARY KEY (alerta_id),
        CONSTRAINT FK_ALERTA_DESERCION_CLIENTE FOREIGN KEY (cliente_id) REFERENCES dbo.CLIENTE (usuario_id),
        CONSTRAINT FK_ALERTA_DESERCION_PREDICCION FOREIGN KEY (prediccion_id) REFERENCES dbo.PREDICCION_DESERCION (prediccion_id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ALERTA_DESERCION_CLIENTE_RIESGO_ESTADO' AND object_id = OBJECT_ID(N'dbo.ALERTA_DESERCION'))
    CREATE INDEX IX_ALERTA_DESERCION_CLIENTE_RIESGO_ESTADO ON dbo.ALERTA_DESERCION (cliente_id, nivel_riesgo, estado);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ALERTA_DESERCION_FECHA' AND object_id = OBJECT_ID(N'dbo.ALERTA_DESERCION'))
    CREATE INDEX IX_ALERTA_DESERCION_FECHA ON dbo.ALERTA_DESERCION (fecha_generacion);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ALERTA_DESERCION_prediccion_id' AND object_id = OBJECT_ID(N'dbo.ALERTA_DESERCION'))
    CREATE INDEX IX_ALERTA_DESERCION_prediccion_id ON dbo.ALERTA_DESERCION (prediccion_id);
GO

-- 3. CONFIGURACION_GENERAL (solo parametros de riesgo; los demas campos tienen valor por defecto)
IF OBJECT_ID(N'dbo.CONFIGURACION_GENERAL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CONFIGURACION_GENERAL
    (
        configuracion_id           INT IDENTITY(1,1) NOT NULL,
        nombre_gimnasio            NVARCHAR(150) NOT NULL CONSTRAINT DF_CONFIG_nombre DEFAULT N'KRO Training',
        telefono_contacto          NVARCHAR(30)  NOT NULL CONSTRAINT DF_CONFIG_telefono DEFAULT N'',
        correo_institucional       NVARCHAR(150) NOT NULL CONSTRAINT DF_CONFIG_correo DEFAULT N'',
        direccion                  NVARCHAR(250) NOT NULL CONSTRAINT DF_CONFIG_direccion DEFAULT N'',
        dias_inactividad_riesgo    INT NOT NULL CONSTRAINT DF_CONFIG_dias DEFAULT 30,
        umbral_riesgo_alto         DECIMAL(5,2) NOT NULL CONSTRAINT DF_CONFIG_umbral DEFAULT 70,
        alertas_desercion_activas  BIT NOT NULL CONSTRAINT DF_CONFIG_alertas DEFAULT 1,
        mensaje_bienvenida         NVARCHAR(500) NOT NULL CONSTRAINT DF_CONFIG_bienvenida DEFAULT N'',
        fecha_actualizacion        DATETIME2 NOT NULL CONSTRAINT DF_CONFIG_fecha DEFAULT (SYSDATETIME()),
        administrador_id           INT NOT NULL,
        CONSTRAINT PK_CONFIGURACION_GENERAL PRIMARY KEY (configuracion_id),
        CONSTRAINT FK_CONFIGURACION_GENERAL_ADMINISTRADOR FOREIGN KEY (administrador_id) REFERENCES dbo.ADMINISTRADOR (usuario_id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CONFIGURACION_GENERAL_administrador_id' AND object_id = OBJECT_ID(N'dbo.CONFIGURACION_GENERAL'))
    CREATE INDEX IX_CONFIGURACION_GENERAL_administrador_id ON dbo.CONFIGURACION_GENERAL (administrador_id);
GO

-- 4. MEDIDA_CORPORAL: nuevas medidas (todas opcionales)
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'edad') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD edad INT NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'pecho') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD pecho DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'brazo_izquierdo') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD brazo_izquierdo DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'brazo_derecho') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD brazo_derecho DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'pierna_derecha') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD pierna_derecha DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'pierna_izquierda') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD pierna_izquierda DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'abdomen') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD abdomen DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'pantorrilla_izquierda') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD pantorrilla_izquierda DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'pantorrilla_derecha') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD pantorrilla_derecha DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'imc') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD imc DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'grasa_corporal_porcentaje') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD grasa_corporal_porcentaje DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'masa_muscular_porcentaje') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD masa_muscular_porcentaje DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'grasa_visceral_porcentaje') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD grasa_visceral_porcentaje DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.MEDIDA_CORPORAL', 'edad_metabolica') IS NULL ALTER TABLE dbo.MEDIDA_CORPORAL ADD edad_metabolica INT NULL;
GO

-- 5. PLAN_MEMBRESIA: numero de personas por plan (1 = individual)
IF COL_LENGTH('dbo.PLAN_MEMBRESIA', 'numero_personas') IS NULL
    ALTER TABLE dbo.PLAN_MEMBRESIA ADD numero_personas INT NOT NULL
        CONSTRAINT DF_PLAN_MEMBRESIA_numero_personas DEFAULT 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PLAN_MEMBRESIA_numero_personas')
    ALTER TABLE dbo.PLAN_MEMBRESIA ADD CONSTRAINT CK_PLAN_MEMBRESIA_numero_personas CHECK (numero_personas > 0);
GO
PRINT 'Bloque 2026-12 aplicado.';
GO

/* ==========================================================================
   Cambios 2026-12 (parte 2): PLAN SEMANAL DE RUTINAS. Bloque IDEMPOTENTE.
   Seleccionar TODO este bloque (desde este comentario hasta el ultimo GO) y
   ejecutarlo en SSMS sobre la base KRO_Training. No contiene DROP ni USE.
   Crea la tabla RUTINA_SEMANAL: que rutina le toca a cada cliente cada dia
   (1 = lunes ... 7 = domingo). rutina_id NULL = dia de descanso.
   ========================================================================== */

IF OBJECT_ID(N'dbo.RUTINA_SEMANAL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RUTINA_SEMANAL
    (
        cliente_id           INT NOT NULL,
        dia_semana           TINYINT NOT NULL,
        rutina_id            INT NULL,
        entrenador_id        INT NOT NULL,
        fecha_actualizacion  DATETIME2 NOT NULL CONSTRAINT DF_RUTINA_SEMANAL_fecha DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_RUTINA_SEMANAL PRIMARY KEY (cliente_id, dia_semana),
        CONSTRAINT CK_RUTINA_SEMANAL_DIA CHECK (dia_semana BETWEEN 1 AND 7),
        CONSTRAINT FK_RUTINA_SEMANAL_CLIENTE FOREIGN KEY (cliente_id) REFERENCES dbo.CLIENTE (usuario_id),
        -- Si se elimina la rutina, ese dia queda como descanso.
        CONSTRAINT FK_RUTINA_SEMANAL_RUTINA FOREIGN KEY (rutina_id) REFERENCES dbo.RUTINA (rutina_id) ON DELETE SET NULL,
        CONSTRAINT FK_RUTINA_SEMANAL_ENTRENADOR FOREIGN KEY (entrenador_id) REFERENCES dbo.ENTRENADOR (usuario_id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RUTINA_SEMANAL_RUTINA' AND object_id = OBJECT_ID(N'dbo.RUTINA_SEMANAL'))
    CREATE INDEX IX_RUTINA_SEMANAL_RUTINA ON dbo.RUTINA_SEMANAL (rutina_id);
GO
PRINT 'Bloque 2026-12 (parte 2, plan semanal) aplicado.';
GO