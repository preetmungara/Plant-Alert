import type { Metadata } from "next";
import Header from "@/components/Header";
import Toasts from "@/components/Toasts";
import "./globals.css";

export const metadata: Metadata = {
  title: "Plant Alert",
  description: "Plant health, alerts and maintenance",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en">
      <body>
        <Header />
        <main>{children}</main>
        <Toasts />
      </body>
    </html>
  );
}
