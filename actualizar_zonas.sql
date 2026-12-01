START TRANSACTION;
ALTER TABLE `ZONAS` ADD `IdProvincia` int NULL;

CREATE TABLE `PROVINCIAS` (
    `IdProvincia` int NOT NULL AUTO_INCREMENT,
    `Nombre` varchar(100) NOT NULL,
    `Activa` tinyint(1) NOT NULL,
    PRIMARY KEY (`IdProvincia`)
);

CREATE UNIQUE INDEX `IX_ZONAS_IdProvincia_Nombre` ON `ZONAS` (`IdProvincia`, `Nombre`);

CREATE UNIQUE INDEX `IX_PROVINCIAS_Nombre` ON `PROVINCIAS` (`Nombre`);

ALTER TABLE `ZONAS` ADD CONSTRAINT `FK_ZONAS_PROVINCIAS_IdProvincia` FOREIGN KEY (`IdProvincia`) REFERENCES `PROVINCIAS` (`IdProvincia`) ON DELETE RESTRICT;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261201123728_CiudadesPorProvincia', '10.0.14');

COMMIT;

