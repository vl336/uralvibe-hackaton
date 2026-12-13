import { useParams, useSearchParams } from 'react-router';
import { BoardPage } from '../board-page/BoardPage';
import { DashboardCatalog } from '../dashboard-catalog/DashboardCatalog';

export function DashboardsPage() {
  const { id } = useParams();
  const [params] = useSearchParams();
  const white = params.get('theme') === 'white';
  const conversation = params.get('conversationId') ?? '';
  const share = params.get('shareToken');
  if (!id) return <DashboardCatalog white={white} />;
  return <BoardPage key={JSON.stringify([id, conversation, share])}
    id={id} white={white} conversation={conversation} share={share} />;
}
