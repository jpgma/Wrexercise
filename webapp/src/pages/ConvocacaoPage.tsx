import { useParams } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { DetalheConvocacao } from "@/features/jogo";

export function ConvocacaoPage() {
  const { id = "", convocacaoId = "" } = useParams();

  return (
    <div className="mx-auto max-w-xl">
      <PageHeader
        title="Convocação"
        subtitle="A carta Global da galera"
        back="anterior"
      />
      <DetalheConvocacao grupoId={id} convocacaoId={convocacaoId} />
    </div>
  );
}
