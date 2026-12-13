import type { Metadata } from "next";
import Link from "next/link";
import { Suspense } from "react";
import { PlainSectionLinks, SectionLinks } from "./_components/section-links";
import "./tokens.css";
import "./globals.css";

export const metadata: Metadata = {
  title: "Archivo Munin",
  description: "Explora las fuentes de la actividad pública de Cantabria y del Congreso. Consulta la cobertura de financiación, pagos y vínculos.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="es">
      <body>
        <header className="site-header">
          <nav aria-label="Principal">
            <Link href="/" className="site-name">
              <svg aria-hidden="true" className="site-eye" viewBox="0 0 52 50"><use href="#eye" /></svg>
              Archivo Munin
            </Link>
            <div className="site-sections">
              <Suspense fallback={<PlainSectionLinks />}>
                <SectionLinks />
              </Suspense>
            </div>
          </nav>
        </header>
        {children}
      </body>
    </html>
  );
}
