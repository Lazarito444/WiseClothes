import { OutfitDto } from './outfit-dto';
/**
 * Community feed post.
 */
export interface CommunityPostDto {
  id: string;
  authorUserId: string;
  authorDisplayName: string;
  caption: string | null;
  outfit: OutfitDto;
  likeCount: number;
}
