import { Navigate, useNavigate, useParams } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { useFeatureFlag } from "@/features/autenticacao";
import { DetalheConvocacao } from "@/features/jogo";

export function ConvocacaoPage() {
  const navigate = useNavigate();
  const { id = "", convocacaoId = "" } = useParams();
  const todoMundo = useFeatureFlag("TodoMundo");

  // A sessão já carregou quando a página abre (as rotas privadas esperam por ela).
  if (!todoMundo) return <Navigate to={`/grupos/${id}`} replace />;

  return (
    <div className="mx-auto max-w-xl">
      <PageHeader
        title="TODO MUNDO"
        subtitle="A convocação da galera"
        action={
          <button
            type="button"
            className="btn-ghost"
            onClick={() => void navigate(-1)}
          >
            Voltar
          </button>
        }
      />
      <DetalheConvocacao grupoId={id} convocacaoId={convocacaoId} />
    </div>
  );
}
