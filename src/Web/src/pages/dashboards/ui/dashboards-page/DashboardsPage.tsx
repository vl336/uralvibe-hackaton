import { useParams, useSearchParams } from 'react-router';
import { DashboardBuilder } from '@/widgets/dashboard-builder';
import { BuilderChat } from '../builder-chat/BuilderChat';
import { DashboardCatalog } from '../dashboard-catalog/DashboardCatalog';

export function DashboardsPage() {
  const { id } = useParams();
  const [params] = useSearchParams();
  const white = params.get('theme') === 'white';
  const conversation = params.get('conversationId') ?? '';
  const share = params.get('shareToken');
  if (!id) return <DashboardCatalog white={white} />;
  return <DashboardBuilder Chat={BuilderChat} key={JSON.stringify([id, conversation, share])}
    id={id} white={white} conversation={conversation} share={share} />;
}
