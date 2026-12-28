// The guides of the API whose page is open; none, and no tab « Guides », when it has none or they cannot be read.
import type { ApiGuides } from '../../../shared/kernel/foundry';
import { useBesideApi } from '../../../shared/useBesideApi/useBesideApi';
import { readGuides } from '../../application/guides';
import type { GuidesGateway } from '../../application/GuidesGateway';

export const useApiGuides = (api: GuidesGateway, name: string | null): ApiGuides | null => useBesideApi(readGuides, api, name);
