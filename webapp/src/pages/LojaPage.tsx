import { PageHeader } from "@/components/PageHeader";
import { LojaCartas } from "@/features/jogo";

export function LojaPage() {
  return (
    <div className="mx-auto max-w-xl">
      <PageHeader
        title="Loja"
        subtitle="Cartas para provocar a turma"
        back="anterior"
      />
      <LojaCartas />
    </div>
  );
}
