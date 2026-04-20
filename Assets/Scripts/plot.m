% Define the corresponding points
points1 = [
    -33.376, 107.230, -22.059;
    -20.653, 58.458, -18.281;
    -49.075, 60.342, 84.363;
    -10.526, 162.426, -18.743;
    -40.979, 59.186, 32.306;
    -34.275, 111.313, 84.167;
    -10.027, 161.329, 85.745;
    -29.511, 161.205, 31.015;
    -62.072, 109.811, 29.177
];

points2 = [
    20, 50, 0;
    10, 100, 0;
    40, 100, 100;
    0, 0, 0;
    30, 100, 50;
    20, 50, 100;
    0, 0, 100;
    20, 0, 50;
    50, 50, 50
];

% Compute the centroid of each set of points
centroid1 = mean(points1);
centroid2 = mean(points2);

% Center the points
centered1 = points1 - centroid1;
centered2 = points2 - centroid2;

% Compute the cross-covariance matrix
H = centered2' * centered1;

% Compute the SVD of H
[U, ~, V] = svd(H);

% Compute the rotation matrix
R = V * U';

% Ensure a right-handed coordinate system
if det(R) < 0
    V(:,3) = -V(:,3);
    R = V * U';
end

% Compute the translation vector
t = centroid2' - R * centroid1';

% Transform points1 to align with points2
aligned_points1 = (R * points1' + t)';

% Plot the points after registration and show displacement
figure;
scatter3(points2(:,1), points2(:,2), points2(:,3), 50, 'b', 'filled');
hold on;
scatter3(aligned_points1(:,1), aligned_points1(:,2), aligned_points1(:,3), 50, 'r', 'filled');

% Draw lines to show displacement
for i = 1:size(points2, 1)
    plot3([points2(i,1), aligned_points1(i,1)], ...
          [points2(i,2), aligned_points1(i,2)], ...
          [points2(i,3), aligned_points1(i,3)], 'k-');
end

legend('Target Points', 'Aligned Points');
xlabel('X');
ylabel('Y');
zlabel('Z');
title('3D Point Registration with Displacement');
grid on;
axis equal;

% Calculate and display displacement for each point
displacements = sqrt(sum((aligned_points1 - points2).^2, 2));

disp('Displacements after registration:');
for i = 1:size(points2, 1)
    fprintf('Point %d: %.4f\n', i, displacements(i));
end

% Display the transformation
disp('Rotation matrix:');
disp(R);
disp('Translation vector:');
disp(t);