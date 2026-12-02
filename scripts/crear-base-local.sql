-- Crea la base y el usuario de desarrollo de Archivo Munin en un MySQL local.
--
-- 1. Ábrelo en MySQL Workbench conectado como administrador (root).
-- 2. Cambia 'cambia-esta-clave' (dos veces) por la MYSQL_PASSWORD de tu .env.
-- 3. Ejecútalo entero (el rayo, o Ctrl+Mayús+Intro).
--
-- Se puede repetir: no borra nada y vuelve a poner la clave al usuario.

CREATE DATABASE IF NOT EXISTS munin
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

CREATE USER IF NOT EXISTS 'munin'@'localhost' IDENTIFIED BY 'cambia-esta-clave';
ALTER USER 'munin'@'localhost' IDENTIFIED BY 'cambia-esta-clave';

GRANT ALL PRIVILEGES ON munin.* TO 'munin'@'localhost';
