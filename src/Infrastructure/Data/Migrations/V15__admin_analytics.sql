UPDATE public.access_roles
SET permissions = array_append(permissions, 'analytics.execute')
WHERE code = 'ADMIN'
  AND NOT ('analytics.execute' = ANY(permissions));
