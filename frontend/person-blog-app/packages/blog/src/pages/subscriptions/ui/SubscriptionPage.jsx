import { Button, ButtonLink, State } from '@/shared/ui';
import { useEffect, useState } from "react";
import { getSubscriber } from "@/shared/api/generated/subscriber/subscriber";
import { Link } from "react-router-dom";
import styles from './SubscriptionPage.module.css';
import { PageShell } from '@/widgets/page-shell';

const subscriberApi = getSubscriber();

const SubscriptionPage = function () {
    const [subscriptions, setSubscriptions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [pagination, setPagination] = useState({
        page: 1,
        size: 20,
        totalPages: 1,
        totalCount: 0
    });

    useEffect(() => {
        const fetchSubscriptions = async () => {
            try {
                setLoading(true);
                const response = await subscriberApi.getApiSubscriberSubscriptions({
                    page: pagination.page,
                    size: pagination.size
                });

                setSubscriptions(response.data.items);
                setPagination(prev => ({
                    ...prev,
                    totalPages: response.data.totalPageCount,
                    totalCount: response.data.totalPostsCount
                }));
            } catch (err) {
                setError("Не удалось загрузить подписки. Попробуйте позже.");
                console.error("Error fetching subscriptions:", err);
            } finally {
                setLoading(false);
            }
        };

        fetchSubscriptions();
    }, [pagination.page, pagination.size]);

    const handlePageChange = (newPage) => {
        if (newPage > 0 && newPage <= pagination.totalPages) {
            setPagination(prev => ({ ...prev, page: newPage }));
        }
    };

    if (loading) {
        return (
            <div className={styles.container}>
                <State kind="loading">Загрузка подписок...</State>
            </div>
        );
    }

    if (error) {
        return (
            <div className={styles.container}>
                <State kind="error">{error}</State>
            </div>
        );
    }

    return (
        <PageShell className={styles.container} contentClassName={styles.content}>
                <h1 className={styles.title}>Мои подписки</h1>
                <p className={styles.count}>Всего подписок: {pagination.totalCount}</p>

                {subscriptions.length === 0 ? (
                    <State panel title="У вас пока нет подписок" action={<ButtonLink to="/channels">Найти каналы</ButtonLink>} />
                ) : (
                    <>
                        <div className={styles.grid}>
                            {subscriptions.map(channel => (
                                <Link
                                    to={`/channel/${channel.id}`}
                                    key={channel.id}
                                    className={styles.card}
                                >
                                    <div className={styles.avatarContainer}>
                                        <div className={styles.avatar}>
                                            {channel.photoUrl ? (
                                                <img src={channel.photoUrl} alt={channel.name} />
                                            ) : (
                                                channel.name.charAt(0).toUpperCase()
                                            )}
                                        </div>
                                        <div className={styles.info}>
                                            <h3 className={styles.channelName}>{channel.name}</h3>
                                            <p className={styles.subscribers}>
                                                {channel.subscribersCount} подписчиков
                                            </p>
                                            <p className={styles.description}>
                                                {channel.description || "Нет описания"}
                                            </p>
                                        </div>
                                    </div>
                                </Link>
                            ))}
                        </div>

                        {pagination.totalPages > 1 && (
                            <div className={styles.pagination}>
                                <Button type="button" variant="secondary"
                                    onClick={() => handlePageChange(pagination.page - 1)}
                                    disabled={pagination.page === 1}
                                >
                                    Назад
                                </Button>
                                <span>Страница {pagination.page} из {pagination.totalPages}</span>
                                <Button type="button" variant="secondary"
                                    onClick={() => handlePageChange(pagination.page + 1)}
                                    disabled={pagination.page === pagination.totalPages}
                                >
                                    Вперед
                                </Button>
                            </div>
                        )}
                    </>
                )}
        </PageShell>
    );
};

export default SubscriptionPage;
