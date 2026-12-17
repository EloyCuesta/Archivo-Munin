import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { ConceptItem, NatureGlossary } from "@/app/_components/economic-concept";
import groups from "@/app/_components/economic-concept.module.css";
import shell from "@/app/_components/public-page.module.css";
import { listInstitutionScales, type PublicEconomicConcept } from "@/lib/economic-concepts";
import { getInstitution } from "@/lib/institutions";

// Como la ficha de una persona (web/AGENTS.md): la página completa es estática y la primera
// visita espera a generarla, para que una institución que no existe dé un 404 de verdad.
export const ensureStatic = "navigation";
export const instant = false;

// Un marcador que nunca es un slug válido: la compilación no llama a la API.
const BUILD_PLACEHOLDER = "__compilacion__";

export function generateStaticParams() {
  return [{ slug: BUILD_PLACEHOLDER }];
}

async function load(slug: string) {
  if (slug === BUILD_PLACEHOLDER) {
    return null;
  }
  const institution = await getInstitution(slug);
  return institution ? { institution, scales: await listInstitutionScales(slug) } : null;
}

export async function generateMetadata({
  params,
}: PageProps<"/instituciones/[slug]/retribuciones">): Promise<Metadata> {
  const data = await load((await params).slug);
  if (!data) {
    notFound();
  }
  return { title: `Retribuciones según la norma · ${data.institution.name} · Archivo Munin` };
}

/** Los baremos agrupados por el cargo de la norma, en el orden que da la API. */
function byRole(scales: PublicEconomicConcept[]): [string, PublicEconomicConcept[]][] {
  const roles = new Map<string, PublicEconomicConcept[]>();
  for (const scale of scales) {
    const role = scale.role ?? "";
    roles.set(role, [...(roles.get(role) ?? []), scale]);
  }
  return [...roles];
}

/**
 * Los baremos de una institución (T17): lo que corresponde a cada cargo según la norma. No dice
 * lo que cobra ninguna persona: eso, si consta, está en su ficha como cifra declarada o pago
 * documentado.
 */
export default async function InstitutionScalesPage({ params }: PageProps<"/instituciones/[slug]/retribuciones">) {
  const data = await load((await params).slug);
  if (!data) {
    notFound();
  }
  const { institution, scales } = data;

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        {institution.scope === "regional" && (
          <p className={`${shell.lead} ${shell.small}`}>
            <Link href={`/autonomicos/${institution.slug}`}>{institution.name}</Link>
          </p>
        )}
        <h1>Retribuciones según la norma: {institution.name}</h1>
        <p className={shell.lead}>
          Lo que corresponde a cada cargo de esta institución según la norma que lo fija. Un baremo no dice lo que ha
          cobrado ninguna persona.
        </p>
        {institution.isDemo && (
          <p className={shell.notice} role="note">
            Institución de demostración: los baremos y sus fuentes son ficticios.
          </p>
        )}
      </header>

      <section aria-labelledby="baremos">
        <h2 id="baremos">Baremos por cargo</h2>
        <NatureGlossary natures={["scale", "declared", "paid"]} />
        <p className={shell.sectionIntro}>
          Cada importe, con su unidad, su vigencia y su fuente. No se suman ni se convierten en totales. Lo declarado y
          lo pagado a cada persona está en su ficha.
        </p>
        {scales.length === 0 ? (
          <p className={shell.empty}>Aún no hay baremos publicados de esta institución.</p>
        ) : (
          byRole(scales).map(([role, items]) => (
            <div key={role} className={groups.group}>
              <h3>{role}</h3>
              <ul className={shell.records}>
                {items.map((scale) => (
                  <ConceptItem key={scale.id} concept={scale} />
                ))}
              </ul>
            </div>
          ))
        )}
      </section>
    </main>
  );
}
