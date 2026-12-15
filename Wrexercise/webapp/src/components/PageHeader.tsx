import { ChevronLeft } from "lucide-react";
import type { ReactNode } from "react";
import { Link, useNavigate } from "react-router";

type PageHeaderProps = {
  title: string;
  /**
   * Para onde o botão voltar leva. `"anterior"`: a tela de onde a pessoa veio, para as telas que abrem de
   * vários lugares (Loja, Notificações); sem tela anterior, vai para o início.
   */
  back?: string;
  subtitle?: string;
  action?: ReactNode;
};

const classesVoltar =
  "grid size-11 shrink-0 place-items-center rounded-lg border-2 border-outline bg-surface tap";

export function PageHeader({ title, back, subtitle, action }: PageHeaderProps) {
  const navigate = useNavigate();
  return (
    <header className="mb-5 flex items-center gap-3">
      {back === "anterior" ? (
        <button
          type="button"
          aria-label="Voltar"
          className={classesVoltar}
          onClick={() =>
            void (window.history.state?.idx > 0 ? navigate(-1) : navigate("/"))
          }
        >
          <ChevronLeft aria-hidden="true" className="size-5" />
        </button>
      ) : back ? (
        <Link to={back} aria-label="Voltar" className={classesVoltar}>
          <ChevronLeft aria-hidden="true" className="size-5" />
        </Link>
      ) : null}
      <div className="min-w-0 flex-1">
        <h1 className="truncate text-3xl uppercase">{title}</h1>
        {subtitle && <p className="text-sm text-muted">{subtitle}</p>}
      </div>
      {action}
    </header>
  );
}

export function SectionTitle({
  children,
  action,
}: {
  children: ReactNode;
  action?: ReactNode;
}) {
  return (
    <div className="mt-7 mb-3 flex items-center justify-between gap-3">
      <h2 className="text-xl uppercase">{children}</h2>
      {action}
    </div>
  );
}
