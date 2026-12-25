/* Danesh School Phase 6 - run once on the existing Phase 5 database. */
IF OBJECT_ID(N'dbo.TransportVehicles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TransportVehicles (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransportVehicles PRIMARY KEY,
        PlateNumber nvarchar(30) NOT NULL,
        Model nvarchar(120) NOT NULL,
        Capacity int NOT NULL,
        Notes nvarchar(500) NULL,
        IsActive bit NOT NULL CONSTRAINT DF_TransportVehicles_IsActive DEFAULT 1,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TransportVehicles_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL
    );
    CREATE UNIQUE INDEX IX_TransportVehicles_PlateNumber ON dbo.TransportVehicles(PlateNumber);
END;
IF OBJECT_ID(N'dbo.TransportRoutes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TransportRoutes (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransportRoutes PRIMARY KEY,
        Name nvarchar(160) NOT NULL,
        Direction nvarchar(20) NOT NULL,
        DriverName nvarchar(160) NOT NULL,
        DriverPhone nvarchar(40) NOT NULL,
        VehicleId int NOT NULL,
        IsActive bit NOT NULL CONSTRAINT DF_TransportRoutes_IsActive DEFAULT 1,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TransportRoutes_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_TransportRoutes_TransportVehicles FOREIGN KEY (VehicleId) REFERENCES dbo.TransportVehicles(Id)
    );
END;
IF OBJECT_ID(N'dbo.TransportStops', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TransportStops (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransportStops PRIMARY KEY,
        RouteId int NOT NULL,
        Name nvarchar(160) NOT NULL,
        Sequence int NOT NULL,
        PickupTime nvarchar(5) NOT NULL,
        Address nvarchar(300) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TransportStops_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_TransportStops_TransportRoutes FOREIGN KEY (RouteId) REFERENCES dbo.TransportRoutes(Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_TransportStops_RouteId_Sequence ON dbo.TransportStops(RouteId, Sequence);
END;
IF OBJECT_ID(N'dbo.StudentTransportAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StudentTransportAssignments (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentTransportAssignments PRIMARY KEY,
        StudentId int NOT NULL,
        RouteId int NOT NULL,
        StopId int NOT NULL,
        Direction nvarchar(20) NOT NULL,
        StartsOn date NOT NULL,
        EndsOn date NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_StudentTransportAssignments_Status DEFAULT N'Active',
        Notes nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_StudentTransportAssignments_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_StudentTransportAssignments_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id),
        CONSTRAINT FK_StudentTransportAssignments_TransportRoutes FOREIGN KEY (RouteId) REFERENCES dbo.TransportRoutes(Id),
        CONSTRAINT FK_StudentTransportAssignments_TransportStops FOREIGN KEY (StopId) REFERENCES dbo.TransportStops(Id)
    );
    CREATE INDEX IX_StudentTransportAssignments_StudentId_RouteId_StartsOn ON dbo.StudentTransportAssignments(StudentId, RouteId, StartsOn);
END;
IF OBJECT_ID(N'dbo.TransportTrips', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TransportTrips (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransportTrips PRIMARY KEY,
        RouteId int NOT NULL,
        TripDate date NOT NULL,
        Direction nvarchar(20) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_TransportTrips_Status DEFAULT N'Planned',
        StartedAtUtc datetime2 NULL,
        CompletedAtUtc datetime2 NULL,
        Notes nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TransportTrips_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_TransportTrips_TransportRoutes FOREIGN KEY (RouteId) REFERENCES dbo.TransportRoutes(Id)
    );
    CREATE UNIQUE INDEX IX_TransportTrips_RouteId_TripDate_Direction ON dbo.TransportTrips(RouteId, TripDate, Direction);
END;
