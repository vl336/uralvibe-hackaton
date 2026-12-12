export type User = {
  id: string;
  email: string;
  name: string;
  role: string;
  access?: {
    permissions: readonly string[];
    allOrganizations: boolean;
    organizationScopes: readonly {
      organizationUnitId: number;
      includeChildren: boolean;
    }[];
  };
};
