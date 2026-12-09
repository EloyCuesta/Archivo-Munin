# Instituciones y legislaturas

Cómo entra en el archivo una institución, como el Parlamento de Cantabria, y una de sus legislaturas: desde qué fuente, qué se comprueba y qué se guarda (CAN01 del [calendario de Cantabria](../Calendario_Cantabria.md); D-31 en `docs/decisiones.md`). Solo da de alta la institución y la legislatura. Los grupos son de CAN02, y los diputados, de CAN04.

## Ámbito

Una sola tabla, `institutions`, para el Congreso y los parlamentos autonómicos (`docs/modelo-de-datos.md`). El ámbito las distingue: `State` (estatal) o `Regional` (autonómico). Una autonómica lleva además su territorio, la comunidad autónoma. El ámbito y el territorio son una clasificación del archivo: si la fuente no los da, la referencia dice que se deducen del nombre. Una persona puede tener cargos en dos instituciones: cada cargo es de una legislatura, y la legislatura, de una institución.

## El lote

Una carpeta con `lote.json`. El primero es el de la XI legislatura del Parlamento de Cantabria, en `datos/cantabria/parlamento/xi/`, con su [LEEME](../datos/cantabria/parlamento/xi/LEEME.md).

| Campo | Qué es |
| --- | --- |
| `institution.slug` | El identificador estable, para enlaces y para el filtro `institution` de `GET /people`: `parlamento-de-cantabria` |
| `institution.name`, `institution.shortName` | El nombre como lo da la fuente y, si lo da, el corto (o `null`) |
| `institution.scope` | `State` o `Regional` |
| `institution.territory` | La comunidad autónoma. Obligatorio en `Regional`; `null` en `State` |
| `institution.reference` | Dónde están esos datos dentro de la fuente |
| `legislature.name` | Su nombre en la base, como en el Congreso: «XI legislatura» |
| `legislature.startsOn`, `legislature.endsOn` | AAAA-MM-DD. El fin, `null` si sigue abierta |
| `legislature.reference` | Dónde están las fechas dentro de la fuente, con el rótulo que usa |
| `source` | `url` (https), `title`, `publisher`, `publishedOn` (o `null`) y `accessedOn`, el día de la consulta |
| `note` | Texto libre |

Un campo desconocido, un texto con espacios en los extremos o caracteres invisibles, un ámbito que no es `State` ni `Regional` o que no casa con el territorio, un fin anterior al inicio o una fecha posterior a la consulta paran el lote. La consulta no puede ser posterior a hoy.

## Comprobar y registrar

```bash
dotnet run --project api/ArchivoMunin.Api -- registrar-institucion comprobar datos/cantabria/parlamento/xi
dotnet run --project api/ArchivoMunin.Api -- registrar-institucion aplicar datos/cantabria/parlamento/xi
```

`comprobar` lee el lote sin abrir la base. `aplicar` aplica las migraciones pendientes y, en una transacción, da de alta lo que falta, con una fuente para los dos (la misma página consultada el mismo día se reutiliza). Reconoce la institución por su identificador y la legislatura por su nombre dentro de ella. Lo que ya está no se cambia nunca: una diferencia, también en la referencia o en la fuente (URL, título y consulta), o un registro sin fuente, sale como conflicto (código 2). Una institución de demostración con el mismo identificador para el lote (código 1). Repetirlo no duplica nada.

## Lo que no hace

- No da de alta el Gobierno autonómico, ayuntamientos ni otras cámaras: cada una necesitaría su lote y su fuente.
- No renueva la consulta ni cierra una legislatura: un fin nuevo sale como conflicto (`docs/decisiones.md`, «Pendiente»).
- El Congreso lo sigue dando de alta `importar-diputados`, sin fuente propia en la institución ni en la legislatura.
