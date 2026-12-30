import { useState } from 'react';
import { useParams } from 'react-router-dom';
import { PlaylistCard } from '@/entities/playlist';
import { BigVideoCard } from '@/entities/post';
import { ChannelSubscribeButton } from '@/features/channel-subscription';
import DefaultProfileIcon from '@/shared/assets/defaultProfilePic.png';
import { useIntersectionObserver } from '@/shared/hooks/useIntersectionObserver';
import { getLocalDateTime } from '@/shared/lib/date';
import { State, Tabs } from '@/shared/ui';
import { PageShell } from '@/widgets/page-shell';
import type { ChannelTab } from '../model/types';
import { useChannelPage } from '../model/useChannelPage';
import styles from './ChannelPage.module.css';

const TAB_ITEMS = [
  { id: 'videos', label: 'Видео' },
  { id: 'playlists', label: 'Плейлисты' },
  { id: 'about', label: 'О канале' },
];

interface ChannelPageContentProps {
  channelId: string;
}

const ChannelPageContent = ({ channelId }: ChannelPageContentProps) => {
  const [activeTab, setActiveTab] = useState<ChannelTab>('videos');
  const {
    channel,
    videos,
    playlists,
    isChannelLoading,
    isVideosLoading,
    isPlaylistsLoading,
    channelError,
    videosError,
    playlistsError,
    hasMoreVideos,
    loadMoreVideos,
    updateSubscription,
  } = useChannelPage(channelId, activeTab);
  const { lastElementRef } = useIntersectionObserver({
    onLoadMore: loadMoreVideos,
    hasMore: hasMoreVideos && !isVideosLoading,
  });

  const handleTabChange = (tabId: string) => setActiveTab(tabId as ChannelTab);

  return (
    <PageShell className={styles.channelContainer} contentClassName={styles.profileContainer}>
      {isChannelLoading && !channel && <State panel kind="loading">Загрузка канала...</State>}
      {channelError && !channel && <State panel kind="error">{channelError}</State>}

      {channel && (
        <>
          <header className={styles.profileHeader}>
            <div className={styles.avatarSection}>
              <div className={styles.avatarWrapper}>
                <img
                  src={channel.photoUrl || DefaultProfileIcon}
                  alt={channel.name}
                  className={styles.profileAvatar}
                />
              </div>

              <div className={styles.profileInfo}>
                <h1 className={styles.blogTitle}>{channel.name}</h1>
                <div className={styles.profileMeta}>
                  <span>👥 {channel.subscribersCount} подписчиков</span>
                  <span>📅 Канал создан: {channel.createdAt ? getLocalDateTime(channel.createdAt) : '—'}</span>
                </div>
                {channel.description && <p className={styles.postDescription}>{channel.description}</p>}
              </div>
            </div>

            <ChannelSubscribeButton
              channelId={channelId}
              isSubscribed={channel.isSubscribed}
              onChange={updateSubscription}
            />
          </header>

          <section className={styles.postsSection}>
            <Tabs
              activeTab={activeTab}
              onChange={handleTabChange}
              items={TAB_ITEMS}
              ariaLabel="Разделы канала"
            />

            {activeTab === 'videos' && (
              <div className={styles.postsGrid}>
                {videos.map((video, index) => (
                  <BigVideoCard
                    key={video.id}
                    ref={index === videos.length - 1 ? lastElementRef : undefined}
                    videoCardModel={{
                      postId: video.id,
                      title: video.title || 'Без названия',
                      previewUrl: video.videoInfo.previewUrl,
                      viewCount: video.viewCount,
                      creator: {
                        blogId: channel.id,
                        name: channel.name,
                        avatarUrl: channel.photoUrl,
                      },
                    }}
                  />
                ))}
                {isVideosLoading && <State kind="loading">Загрузка видео...</State>}
                {videosError && <State kind="error">{videosError}</State>}
                {!isVideosLoading && !videosError && videos.length === 0 && (
                  <State>Нет доступных видео</State>
                )}
              </div>
            )}

            {activeTab === 'playlists' && (
              <div className={styles.postsGrid}>
                {playlists.map(playlist => <PlaylistCard key={playlist.id} playlist={playlist} />)}
                {isPlaylistsLoading && <State kind="loading">Загрузка плейлистов...</State>}
                {playlistsError && <State kind="error">{playlistsError}</State>}
                {!isPlaylistsLoading && !playlistsError && playlists.length === 0 && (
                  <State>Нет доступных плейлистов</State>
                )}
              </div>
            )}

            {activeTab === 'about' && (
              <div className={styles.aboutSection}>
                <h2>О канале</h2>
                <p>{channel.description || 'Описание отсутствует'}</p>

                <div className={styles.details}>
                  <div className={styles.detailItem}>
                    <span>Дата создания:</span>
                    <span>{channel.createdAt ? getLocalDateTime(channel.createdAt) : '—'}</span>
                  </div>
                  <div className={styles.detailItem}>
                    <span>Подписчиков:</span>
                    <span>{channel.subscribersCount}</span>
                  </div>
                </div>
              </div>
            )}
          </section>
        </>
      )}
    </PageShell>
  );
};

const ChannelPage = () => {
  const { channelId } = useParams<{ channelId: string }>();

  if (!channelId) {
    return (
      <PageShell className={styles.channelContainer} contentClassName={styles.profileContainer}>
        <State panel kind="error">Не указан идентификатор канала</State>
      </PageShell>
    );
  }

  return <ChannelPageContent key={channelId} channelId={channelId} />;
};

export default ChannelPage;
