"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

/** Las secciones de la navegación principal, en el orden en que se ven. */
const sections = [
  { href: "/autonomicos", label: "Autonómicos" },
  { href: "/politicos", label: "Políticos" },
  { href: "/partidos", label: "Partidos" },
  { href: "/votaciones", label: "Votaciones" },
  { href: "/temas", label: "Temas" },
  { href: "/comparador", label: "Comparar" },
  { href: "/buscar", label: "Buscar citas" },
  { href: "/roadmap", label: "Roadmap" },
] as const;

/**
 * Los enlaces de la navegación principal, con la sección actual marcada: `aria-current="page"`
 * en su portada y `aria-current="true"` en sus páginas interiores (una ficha, por ejemplo).
 */
export function SectionLinks() {
  const pathname = usePathname();
  return sections.map(({ href, label }) => {
    const current = pathname === href ? "page" : pathname.startsWith(`${href}/`) ? "true" : undefined;
    return (
      <Link key={href} href={href} aria-current={current}>
        {label}
      </Link>
    );
  });
}

/**
 * Los mismos enlaces sin marcar. Se ven mientras no se conoce la ruta: al generar la
 * estructura previa de una ficha, cuyo identificador solo se sabe en la visita.
 */
export function PlainSectionLinks() {
  return sections.map(({ href, label }) => (
    <Link key={href} href={href}>
      {label}
    </Link>
  ));
}
