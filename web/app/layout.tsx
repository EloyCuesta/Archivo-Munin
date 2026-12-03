import type { Metadata } from "next";
import Link from "next/link";
import { Suspense } from "react";
import { PlainSectionLinks, SectionLinks } from "./_components/section-links";
import "./tokens.css";
import "./globals.css";

export const metadata: Metadata = {
  title: "Archivo Munin",
  description: "Transparencia política: declaraciones, votos y datos económicos con su fuente.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="es">
      <body>
        <header className="site-header">
          <nav aria-label="Principal">
            <Link href="/" className="site-name">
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
