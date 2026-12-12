export type OrganizationScope = {
  organizationUnitId: number;
  includeChildren: boolean;
};

export type User = {
  id: string;
  email: string;
  name: string;
  role: string;
  canViewUsage: boolean;
  access?: {
    permissions: readonly string[];
    allOrganizations: boolean;
    organizationScopes: readonly OrganizationScope[];
  };
};
